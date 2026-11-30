namespace Craftdig;

public record ServerIdentitySessionSnapshot(
    long ConnectionGeneration,
    ulong TicketRevision,
    ValidatedIdentityTicket Ticket);
