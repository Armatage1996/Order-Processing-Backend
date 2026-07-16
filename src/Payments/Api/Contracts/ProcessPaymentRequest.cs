using System.ComponentModel.DataAnnotations;

namespace Payments.Api.Contracts;

public sealed record ProcessPaymentRequest(
    Guid TransactionId,
    [Required, MaxLength(100)] string OrderId,
    decimal Amount);
