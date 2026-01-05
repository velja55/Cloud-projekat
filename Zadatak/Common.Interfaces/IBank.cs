using Common.Interfaces.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Principal;
using System.Text;
using System.Threading.Tasks;

namespace Common.Interfaces
{
    public interface IBank : ITransaction
    {
        Task<List<BankClient>> ListClients();

        Task<bool> EnlistMoneyTransfer(
           string userId,
           double amount,
           string cardNumber,
           string expiration,
           int cvv);

        Task AddClient(BankClient client);
    }
}
