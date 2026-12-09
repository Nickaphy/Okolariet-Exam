namespace Web.Ports.Helpers
{
    // Something fetched together with its ETag. Sending the ETag back as If-Match makes the server refuse the save (412)
    // if someone else changed it meanwhile.
    public sealed record Versioned<T>(T Value, string? ETag);
}
