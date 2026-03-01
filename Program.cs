using System;
using System.Threading.Tasks;
using Dumpify;

namespace SmartTable
{
    public class Program
    {
        public static async Task Main(string[] args)
        {
            DateTimeOffset d = DateTimeOffset.Now;

            d.Dump();

            d.ToString("yyyy/MM/dd HH:mm:ss").Dump();

            _ = APServer.ProcessingAnync();
        }
    }
}