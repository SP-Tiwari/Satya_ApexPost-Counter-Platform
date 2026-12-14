using System.Diagnostics.CodeAnalysis;

namespace ApexPost.Domain.Notifications;

// The common base type of the void and refund notification records that a
// TransactionBasket exposes; it is empty because each notification carries its
// own data. An interface cannot be the base of a record.
[SuppressMessage("Minor Code Smell", "S2094:Classes should not be empty", Justification = "Base record of the notification hierarchy; records can only derive from records.")]
public abstract record DomainNotification;
