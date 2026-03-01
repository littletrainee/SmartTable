using System.Data;
using System.Text.Json;
using System.Threading.Tasks;
using Dumpify;
using Oracle.ManagedDataAccess.Client;

namespace SmartTable
{
    public class APServer
    {
        public static async Task ProcessingAnync()
        {
            string connectionString = "User ID=pubs;Password=0000;Data Source=(DESCRIPTION=(ADDRESS=(PROTOCOL=TCP)(HOST=localhost)(PORT=1521))(CONNECT_DATA=(SERVICE_NAME=ORCLPDB1)));";

            string sql = @"
SELECT *
  FROM STUDENT
";
            DataTable dataTable = new();
            SmartTable smartTable = null;
            using (OracleConnection oracleConnection = new OracleConnection(connectionString))
            {
                using (OracleCommand oracleCommand = new OracleCommand(sql, oracleConnection))
                {
                    try
                    {
                        if (oracleConnection.State == ConnectionState.Closed)
                        {
                            oracleConnection.Open();
                        }
                        OracleDataReader reader = oracleCommand.ExecuteReader();

                        smartTable = await SmartTable.CreateAsync(reader);
                    }
                    finally
                    {
                        if (oracleConnection.State == ConnectionState.Open)
                        {
                            oracleConnection.Close();
                        }
                    }
                }
            }
            string s = JsonSerializer.Serialize(smartTable);
            s.Dump();

            var b = JsonSerializer.Deserialize<SmartTable>(s);

            dataTable = b.ToDataTable();
            dataTable.Dump();
        }
    }
}
