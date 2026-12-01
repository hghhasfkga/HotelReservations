namespace HotelReservation.Domain.Enums;

public enum ReservationStatus
{
    Pending,
    Confirmed,
    CheckedIn,
    CheckedOut,
    Cancelled
}

public enum PaymentStatus
{
    Pending,
    Paid,
    Refunded,
    Failed
}

public enum PaymentMethod
{
    Cash,
    Card,
    BankTransfer,
    Online
}

public enum RoomStatus
{
    Available,
    Occupied,
    Cleaning,
    Maintenance
}

public enum AlertLevel
{
    Info,
    Warning,
    Critical
}

public enum UserRole
{
    Admin,
    Manager,
    Receptionist,
    Client
}
