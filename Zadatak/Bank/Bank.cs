using System;
using System.Collections.Generic;
using System.Fabric;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Common.Interfaces;
using Common.Interfaces.Models;
using Microsoft.ServiceFabric.Data.Collections;
using Microsoft.ServiceFabric.Services.Communication.Runtime;
using Microsoft.ServiceFabric.Services.Remoting.Runtime;
using Microsoft.ServiceFabric.Services.Runtime;

namespace Bank
{
    /// <summary>
    /// An instance of this class is created for each service replica by the Service Fabric runtime.
    /// </summary>
    internal sealed class Bank : StatefulService, IBank
    {
        //Hardkodovana imena dictionary-a
        private const string ClientsDictionaryName = "clients";
        private const string EnlistedTransactionDictionaryName = "enlistedTransaction";

        public Bank(StatefulServiceContext context)
            : base(context)
        { }

        public async Task AddClient(BankClient client)
        {
            var clients = await this.StateManager.GetOrAddAsync<IReliableDictionary<string, BankClient>>(ClientsDictionaryName);//Dobavlhjamo nas Relaiable dictionary
            using (var tx = this.StateManager.CreateTransaction())
            {
                await clients.AddOrUpdateAsync(tx, client.Id, client, (id, value) => client);//Dodajemo klijenta
                await tx.CommitAsync();
            }
        }

        //Obavlja se transfer novca
        public async Task<bool> EnlistMoneyTransfer(string userId, double amount, string cardNumber, string expiration, int cvv)
        {
            var clients = await this.StateManager.GetOrAddAsync<IReliableDictionary<string, BankClient>>(ClientsDictionaryName);//Dictionary klijenata
            var enlistedTransaction = await this.StateManager.GetOrAddAsync<IReliableDictionary<string, Tuple<string, double>>>(EnlistedTransactionDictionaryName);//Dictionary akcijja koje se obave u banci
            //u clinte smestamo id i samog klijenta, u transakcije smestamo naziv transakcije i par id klijenta i koliko mu se vraca sredstava 
            using (var tx = this.StateManager.CreateTransaction())//pouzdana transackcija nad azure service fabric skladistem
            {
                var clientResult = await clients.TryGetValueAsync(tx, userId);//Nadjemo klijenta po UserId sto je njegovo ime

               
                if (!clientResult.HasValue)
                {
                    return false;
                }

                var client = clientResult.Value;

                // podaci o kartici i CVV moraju da se poklapaju
                if (!string.Equals(client.CardNumber, cardNumber, StringComparison.Ordinal) ||
                    !string.Equals(client.Expiration, expiration, StringComparison.Ordinal) ||
                    client.CVV != cvv)
                {
                    return false;
                }

                // ima li dovoljno para?
                if (client.Balance < amount)
                {
                    return false;
                }

                // rezerviši novac (kao i do sada)
                client.Balance -= amount;
                await clients.SetAsync(tx, userId, client);

                await enlistedTransaction.SetAsync(tx, "current_transaction", new Tuple<string, double>(userId, amount));//dodajemo u enlistedTransaction dictionary informaciju o tekucoj transakciji

                await tx.CommitAsync();
            }

            return true;
        }
        public async Task<List<BankClient>> ListClients()
        {
            var clients = await this.StateManager.GetOrAddAsync<IReliableDictionary<string, BankClient>>(ClientsDictionaryName);
            var result = new List<BankClient>();

            using (var tx = this.StateManager.CreateTransaction())
            {
                var enumerator = (await clients.CreateEnumerableAsync(tx)).GetAsyncEnumerator();
                while (await enumerator.MoveNextAsync(CancellationToken.None))
                {
                    result.Add(enumerator.Current.Value);
                }
            }
            return result;
        }

       
        public Task<bool> Prepare()
        {
            return Task.FromResult(true);
        }

        public async Task Commit()
        {
            var enlistedTransaction = await this.StateManager.GetOrAddAsync<IReliableDictionary<string, Tuple<string, double>>>(EnlistedTransactionDictionaryName);
            using (var tx = this.StateManager.CreateTransaction())//otvaranje transakcije nad SF storageom
            {
                await enlistedTransaction.TryRemoveAsync(tx, "current_transaction");//brisemo transakciju iz enlistedTransaction dictionary-a
                await tx.CommitAsync();//commituje se
            }
        }

        public async Task Rollback()
        {
            var clients = await this.StateManager.GetOrAddAsync<IReliableDictionary<string, BankClient>>(ClientsDictionaryName);//vraca klijente
            var enlistedTransaction = await this.StateManager.GetOrAddAsync<IReliableDictionary<string, Tuple<string, double>>>(EnlistedTransactionDictionaryName);//vraca transalcije

            using (var tx = this.StateManager.CreateTransaction())//krece transakcija
            {
                var transactionValue = await enlistedTransaction.TryGetValueAsync(tx, "current_transaction");//vadimo poslednju transakciju
                if (transactionValue.HasValue)
                {
                    var transactionInfo = transactionValue.Value;
                    string userId = transactionInfo.Item1;//id klijenta
                    double amount = transactionInfo.Item2;//kolicina novca koja se vraca

                    var clientValue = await clients.TryGetValueAsync(tx, userId);
                    if (clientValue.HasValue)
                    {
                        // Vrati klijentu novac na racun
                        var client = clientValue.Value;
                        client.Balance += amount;
                        await clients.SetAsync(tx, userId, client);
                    }

                    await enlistedTransaction.TryRemoveAsync(tx, "current_transaction");//brisemo transakciju iz enlistedTransaction dictionary-a
                }
                await tx.CommitAsync();
            }
        }

      
        protected override IEnumerable<ServiceReplicaListener> CreateServiceReplicaListeners()
        {
          
            return this.CreateServiceRemotingReplicaListeners();
        }

        protected override async Task RunAsync(CancellationToken cancellationToken)//pokretanje samog servisa
        {
            var clients = await this.StateManager.GetOrAddAsync<IReliableDictionary<string, BankClient>>(ClientsDictionaryName);

            // Dodajemo klijenta samo ako vec ne postoji
            using (var tx = this.StateManager.CreateTransaction())
            {
                var clientExists = await clients.ContainsKeyAsync(tx, "Velja Lukic");
                if (!clientExists)
                {
                    var user1 = new BankClient(
                        id: "Velja Lukic",
                        name: "Velja Lukic",
                        balance: 1000.0,
                        cardNumber: "1234567890123456",
                        expiration: "12/25",
                        cvv: 123
                    );
                    await clients.AddAsync(tx, user1.Id, user1);
                }
                await tx.CommitAsync();
            }
        }
    }
}
