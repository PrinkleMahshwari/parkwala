using ParkWala.API.Models;

namespace ParkWala.API.Services
{
    public record PaymentGatewayResult(bool Succeeded, string Reference, string Message);

    public interface IPaymentProcessor
    {
        PaymentMethodType MethodType { get; }
        Task<PaymentGatewayResult> ChargeAsync(decimal amount, string? accountOrMobileHint);
    }

    public class JazzCashProcessor : IPaymentProcessor
    {
        public PaymentMethodType MethodType => PaymentMethodType.JazzCash;

        public Task<PaymentGatewayResult> ChargeAsync(decimal amount, string? accountOrMobileHint)
        {
            if (amount <= 0)
                return Task.FromResult(new PaymentGatewayResult(false, string.Empty, "Amount must be positive."));

            var reference = $"JC-SIM-{Guid.NewGuid():N}"[..18].ToUpperInvariant();
            return Task.FromResult(new PaymentGatewayResult(
                true, reference, "Simulated JazzCash payment approved (sandbox)."));
        }
    }

    public class EasyPaisaProcessor : IPaymentProcessor
    {
        public PaymentMethodType MethodType => PaymentMethodType.EasyPaisa;

        public Task<PaymentGatewayResult> ChargeAsync(decimal amount, string? accountOrMobileHint)
        {
            if (amount <= 0)
                return Task.FromResult(new PaymentGatewayResult(false, string.Empty, "Amount must be positive."));

            var reference = $"EP-SIM-{Guid.NewGuid():N}"[..18].ToUpperInvariant();
            return Task.FromResult(new PaymentGatewayResult(
                true, reference, "Simulated EasyPaisa payment approved (sandbox)."));
        }
    }

    public class NayaPayProcessor : IPaymentProcessor
    {
        public PaymentMethodType MethodType => PaymentMethodType.NayaPay;

        public Task<PaymentGatewayResult> ChargeAsync(decimal amount, string? accountOrMobileHint)
        {
            if (amount <= 0)
                return Task.FromResult(new PaymentGatewayResult(false, string.Empty, "Amount must be positive."));

            var reference = $"NP-SIM-{Guid.NewGuid():N}"[..18].ToUpperInvariant();
            return Task.FromResult(new PaymentGatewayResult(
                true, reference, "Simulated NayaPay payment approved (sandbox)."));
        }
    }

    public class CardPaymentProcessor : IPaymentProcessor
    {
        public PaymentMethodType MethodType => PaymentMethodType.DebitCreditCard;

        public Task<PaymentGatewayResult> ChargeAsync(decimal amount, string? accountOrMobileHint)
        {
            if (amount <= 0)
                return Task.FromResult(new PaymentGatewayResult(false, string.Empty, "Amount must be positive."));

            var reference = $"CC-SIM-{Guid.NewGuid():N}"[..18].ToUpperInvariant();
            return Task.FromResult(new PaymentGatewayResult(
                true, reference, "Simulated card payment approved (sandbox)."));
        }
    }
}