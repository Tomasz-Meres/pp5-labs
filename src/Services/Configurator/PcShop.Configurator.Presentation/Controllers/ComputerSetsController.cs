using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using PcShop.Configurator.Application.DTOs;
using PcShop.Configurator.Application.Services;
using PcShop.Configurator.Domain.Exceptions;
using PcShop.Configurator.Presentation.Contracts;

namespace PcShop.Configurator.Presentation.Controllers;

[ApiController]
[Route("api/computer-sets")]
public sealed class ComputerSetsController : ControllerBase
{
    private readonly IComputerSetService _computerSetService;

    public ComputerSetsController(IComputerSetService computerSetService)
    {
        _computerSetService = computerSetService;
    }

    [HttpPost]
    public async Task<ActionResult<ComputerSetDto>> StartConfiguration(
        [FromBody] StartConfigurationRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var created = await _computerSetService.StartConfigurationAsync(
                request.CustomerId,
                request.Currency,
                cancellationToken);

            return CreatedAtAction(
                nameof(GetComputerSet),
                new { computerSetId = created.ComputerSetId },
                created);
        }
        catch (DomainException ex)
        {
            return MapDomainException(ex);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { code = "validation.invalid_argument", message = ex.Message });
        }
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<ComputerSetDto>>> GetComputerSetsByCustomer(
        [FromQuery, BindRequired] Guid customerId,
        CancellationToken cancellationToken)
    {
        try
        {
            var sets = await _computerSetService.GetComputerSetsByCustomerAsync(customerId, cancellationToken);
            return Ok(sets);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { code = "validation.invalid_argument", message = ex.Message });
        }
    }

    [HttpGet("{computerSetId:guid}")]
    public async Task<ActionResult<ComputerSetDto>> GetComputerSet(
        Guid computerSetId,
        CancellationToken cancellationToken)
    {
        try
        {
            var set = await _computerSetService.GetComputerSetAsync(computerSetId, cancellationToken);
            if (set is null)
            {
                return NotFound(new
                {
                    code = "computer_set.not_found",
                    message = $"Computer set '{computerSetId}' was not found."
                });
            }

            return Ok(set);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { code = "validation.invalid_argument", message = ex.Message });
        }
    }

    [HttpPost("{computerSetId:guid}/components")]
    public async Task<ActionResult<ComputerSetDto>> AddComponent(
        Guid computerSetId,
        [FromBody] AddComponentRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var command = new AddComponentCommand(
                request.ComponentId,
                request.Name,
                request.Kind,
                request.PriceAmount,
                request.PriceCurrency,
                request.PowerDrawWatts,
                request.Socket,
                request.MemoryType);

            var updated = await _computerSetService.AddComponentAsync(
                computerSetId,
                command,
                cancellationToken);

            return Ok(updated);
        }
        catch (DomainException ex)
        {
            return MapDomainException(ex);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { code = "validation.invalid_argument", message = ex.Message });
        }
    }

    [HttpDelete("{computerSetId:guid}/components/{componentId:guid}")]
    public async Task<ActionResult<ComputerSetDto>> RemoveComponent(
        Guid computerSetId,
        Guid componentId,
        CancellationToken cancellationToken)
    {
        try
        {
            var updated = await _computerSetService.RemoveComponentAsync(
                computerSetId,
                componentId,
                cancellationToken);

            return Ok(updated);
        }
        catch (DomainException ex)
        {
            return MapDomainException(ex);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { code = "validation.invalid_argument", message = ex.Message });
        }
    }

    [HttpPost("{computerSetId:guid}/validate")]
    public async Task<ActionResult<ComputerSetDto>> ValidateSet(
        Guid computerSetId,
        [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] ValidateComputerSetRequest? request = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            int headroomPercent = request?.PowerHeadroomPercent ?? 20;
            var validated = await _computerSetService.ValidateSetAsync(
                computerSetId,
                headroomPercent,
                cancellationToken);

            return Ok(validated);
        }
        catch (DomainException ex)
        {
            return MapDomainException(ex);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { code = "validation.invalid_argument", message = ex.Message });
        }
    }

    [HttpDelete("{computerSetId:guid}")]
    public async Task<IActionResult> DeleteComputerSet(
        Guid computerSetId,
        CancellationToken cancellationToken)
    {
        try
        {
            await _computerSetService.DeleteComputerSetAsync(computerSetId, cancellationToken);
            return NoContent();
        }
        catch (DomainException ex)
        {
            return MapDomainException(ex);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { code = "validation.invalid_argument", message = ex.Message });
        }
    }

    private ActionResult MapDomainException(DomainException ex) => ex switch
    {
        ComputerSetNotFoundException => NotFound(new { code = ex.Code, message = ex.Message }),

        InvalidMoneyAmountException or
        InvalidCurrencyException or
        InvalidPowerDrawException or
        InvalidSocketTypeException or
        InvalidMemoryTypeException => BadRequest(new { code = ex.Code, message = ex.Message }),

        IncompatibleSocketException socketEx => UnprocessableEntity(new
        {
            code = socketEx.Code,
            message = socketEx.Message,
            existingSocket = socketEx.ExistingSocket.Value,
            candidateSocket = socketEx.CandidateSocket.Value
        }),

        IncompatibleMemoryTypeException memEx => UnprocessableEntity(new
        {
            code = memEx.Code,
            message = memEx.Message,
            existingMemoryType = memEx.ExistingMemoryType.Value,
            candidateMemoryType = memEx.CandidateMemoryType.Value
        }),

        ComponentKindAlreadyPresentException kindEx => UnprocessableEntity(new
        {
            code = kindEx.Code,
            message = kindEx.Message,
            kind = kindEx.Kind.ToString()
        }),

        ComponentNotInSetException missingEx => UnprocessableEntity(new
        {
            code = missingEx.Code,
            message = missingEx.Message,
            componentId = missingEx.ComponentId.Value
        }),

        IncompleteComputerSetException incompleteEx => UnprocessableEntity(new
        {
            code = incompleteEx.Code,
            message = incompleteEx.Message,
            missingKinds = incompleteEx.MissingKinds.Select(k => k.ToString()).ToArray()
        }),

        InsufficientPowerSupplyException powerEx => UnprocessableEntity(new
        {
            code = powerEx.Code,
            message = powerEx.Message,
            requiredPowerWithHeadroomWatts = powerEx.RequiredPowerWithHeadroom.Watts,
            providedPowerWatts = powerEx.ProvidedPower.Watts,
            headroomPercent = powerEx.HeadroomPercent
        }),

        _ => UnprocessableEntity(new { code = ex.Code, message = ex.Message })
    };
}
