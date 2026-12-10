namespace Cinema.ViewModels;

public record QueryInfo(string Method, string Sql, int TrackedEntities, bool NoTracking);
