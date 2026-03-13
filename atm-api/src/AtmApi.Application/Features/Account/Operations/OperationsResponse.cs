namespace AtmApi.Application.Features.Account.Operations;

public record OperationItem(decimal Amount, string Type, DateTime Timestamp);

public record OperationsResponse(
    IReadOnlyList<OperationItem> Data,
    int Page,
    int PageSize,
    int TotalCount,
    bool HasNext);
