using Common.Interfaces.Models;
using Microsoft.ServiceFabric.Services.Remoting;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Common.Interfaces
{
    public interface IBookValidatorService : IService
    {
        Task<ValidationResult> ValidateBookPurchaseAsync(BookPurchase purchase);
    }

    
}
