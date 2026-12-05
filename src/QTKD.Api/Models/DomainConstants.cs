namespace QTKD.Api.Models;

public static class CustomerStatus
{
    public const string Active = "Active";
    public const string Inactive = "Inactive";

    public static readonly IReadOnlySet<string> Allowed =
        new HashSet<string>(StringComparer.Ordinal) { Active, Inactive };
}

public static class ContractStatus
{
    public const string Draft = "Draft";
    public const string PendingApproval = "PendingApproval";
    public const string RevisionRequested = "RevisionRequested";
    public const string Approved = "Approved";

    public static readonly IReadOnlySet<string> EditableStatuses =
        new HashSet<string>(StringComparer.Ordinal) { Draft, RevisionRequested };

    public static readonly IReadOnlySet<string> SubmittableStatuses =
        new HashSet<string>(StringComparer.Ordinal) { Draft, RevisionRequested };
}

public static class PriceListStatus
{
    public const string Active = "Active";
    public const string Inactive = "Inactive";

    public static readonly IReadOnlySet<string> Allowed =
        new HashSet<string>(StringComparer.Ordinal) { Active, Inactive };
}
