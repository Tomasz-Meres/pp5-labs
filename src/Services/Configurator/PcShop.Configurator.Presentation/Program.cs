using Microsoft.OpenApi;
using PcShop.Configurator.Application.Repositories;
using PcShop.Configurator.Application.Services;
using PcShop.Configurator.Presentation.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddOpenApi(options =>
{
    options.OpenApiVersion = OpenApiSpecVersion.OpenApi3_1;
});

builder.Services.AddSingleton<IComputerSetRepository, InMemoryComputerSetRepository>();
builder.Services.AddScoped<IComputerSetService, ComputerSetService>();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();

app.Run();
