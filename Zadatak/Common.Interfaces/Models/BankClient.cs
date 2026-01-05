using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.Serialization;
using System.Text;
using System.Threading.Tasks;

namespace Common.Interfaces.Models
{
    public class BankClient
    {
        public BankClient() { }

        public BankClient(string id, string name, double balance, string cardNumber = "0", string expiration = "0", int cvv = 0)
        {
            Id = id; Name = name; Balance = balance; CardNumber = cardNumber; Expiration = expiration; CVV = cvv;
        }

         public string Id { get; set; }
        public string Name { get; set; }
        public double Balance { get; set; }
        public string CardNumber { get; set; }
        public string Expiration { get; set; }
        public int CVV { get; set; }
    }
}
