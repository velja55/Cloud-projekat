using Common.Interfaces;
using Common.Interfaces.Models;
using Microsoft.ServiceFabric.Services.Communication.Runtime;
using Microsoft.ServiceFabric.Services.Remoting.Runtime;
using Microsoft.ServiceFabric.Services.Runtime;
using System;
using System.Collections.Generic;
using System.Fabric;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace Validator
{
    internal sealed class BookValidatorService : StatelessService, IBookValidatorService
    {
        public BookValidatorService(StatelessServiceContext context)
            : base(context)
        { }

        public Task<ValidationResult> ValidateBookPurchaseAsync(BookPurchase purchase)
        {
            var result = new ValidationResult();

            if (string.IsNullOrWhiteSpace(purchase.BookName))
                result.Errors.Add("Book name is required.");

            if (purchase.Quantity <= 0)
                result.Errors.Add("Quantity must be at least 1.");

            if (string.IsNullOrEmpty(purchase.CardNumber))
            {
                result.Errors.Add("Card number is required.");
            }

            if (string.IsNullOrEmpty(purchase.Expiration)) {
                result.Errors.Add("Expiration is required.");
            }

            if (string.IsNullOrWhiteSpace(purchase.BuyerName))
                result.Errors.Add("Buyer name is required.");

            if (purchase.CVV < 100 || purchase.CVV > 999)
                result.Errors.Add("CVV is invalid.");



            result.IsValid = result.Errors.Count == 0;
            return Task.FromResult(result);
        }

        protected override IEnumerable<ServiceInstanceListener> CreateServiceInstanceListeners()
        {
            return this.CreateServiceRemotingInstanceListeners();
        }
    }
}
