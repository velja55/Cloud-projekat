using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Common.Interfaces
{
    public class BookPurchase
    {
        public string BookId { get; set; }
        public string BookName { get; set; }

        public int Quantity { get; set; }

        public string BuyerName { get; set; }

        public string CardNumber { get; set; }

        public string Expiration { get; set; }

        public int CVV { get; set; }

    }
}
