using PcShop.Configurator.Domain.ValueObjects;

namespace PcShop.Configurator.Domain.Exceptions;

public sealed class IncompatibleSocketException : DomainException
{
    public SocketType ExistingSocket { get; }
    public SocketType CandidateSocket { get; }

    public IncompatibleSocketException(SocketType existingSocket, SocketType candidateSocket)
        : base(
            code: "computer_set.incompatible_socket",
            message: $"Candidate socket '{candidateSocket.Value}' is incompatible with existing socket '{existingSocket.Value}'.")
    {
        ExistingSocket = existingSocket;
        CandidateSocket = candidateSocket;
    }
}
