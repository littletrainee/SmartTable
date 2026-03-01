using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Common;
using System.Text.Json;
using System.Threading.Tasks;

namespace SmartTable
{
    /// <summary>
    /// 提供將資料讀取器轉換為記憶體中表格的功能。
    /// </summary>
    public class SmartTable
    {
        /// <summary>
        /// 取得資料表的欄位名稱陣列。
        /// </summary>
        public string[] ColumnNames { get; init; }
        /// <summary>
        /// 取得資料表的欄位資料型別陣列。
        /// </summary>
        public DataType[] DataTypes { get; init; }
        /// <summary>
        /// 取得資料表的資料列清單。
        /// </summary>
        public List<object[]> Datas { get; init; }
        /// <summary>
        /// 取得資料表的總行數。
        /// </summary>
        public int TotalRows => this.Datas.Count;
        /// <summary>
        /// 取得應用程式伺服器名稱。
        /// </summary>
        public readonly string APServer = Environment.MachineName;

        /// <summary>
        /// 初始化 <see cref="SmartTable"/> 類別的新執行個體。
        /// </summary>
        public SmartTable()
        {

        }

        /// <summary>
        /// 從 <see cref="IDataReader"/> 建立 <see cref="SmartTable"/> 的新執行個體。
        /// </summary>
        /// <param name="dataReader">要讀取的 <see cref="IDataReader"/> 執行個體。</param>
        /// <returns>包含讀取資料的 <see cref="SmartTable"/> 執行個體。</returns>
        /// <exception cref="ArgumentNullException"></exception>
        public static async Task<SmartTable> CreateAsync(IDataReader dataReader)
        {
            ArgumentNullException.ThrowIfNull(dataReader);

            int columnCount = dataReader.FieldCount;
            SmartTable smartTable = new()
            {
                ColumnNames = new string[columnCount],
                DataTypes = new DataType[columnCount],
                Datas = new List<object[]>()
            };

            for (int i = 0; i < columnCount; i++)
            {
                smartTable.ColumnNames[i] = dataReader.GetName(i);
                smartTable.DataTypes[i] = MapDataType(dataReader.GetFieldType(i));
            }

            if (dataReader is DbDataReader dbReaer)
            {
                while (await dbReaer.ReadAsync())
                {
                    smartTable.Datas.Add(ReadRow(dbReaer, columnCount));
                }
                return smartTable;
            }
            while (dataReader.Read())
            {
                smartTable.Datas.Add(ReadRow(dataReader, columnCount));
            }
            return smartTable;
        }

        /// <summary>
        /// 從 <see cref="IDataReader"/> 讀取單行資料。
        /// </summary>
        /// <param name="reader">要讀取的 <see cref="IDataReader"/> 執行個體。</param>
        /// <param name="columnCount">欄位數量。</param>
        /// <returns>包含單行資料的 <see cref="object"/> 陣列。</returns>
        private static object[] ReadRow(IDataReader reader, int columnCount)
        {
            object[] values = new object[columnCount];
            reader.GetValues(values); // 一次性讀取全列數據，效能優於迴圈個別讀取

            for (int i = 0; i < columnCount; i++)
            {
                if (values[i] == DBNull.Value)
                {
                    values[i] = null;
                }
            }
            return values;
        }

        /// <summary>
        /// 將 .NET 型別對應至 <see cref="DataType"/> 列舉。
        /// </summary>
        /// <param name="t">要對應的 <see cref="Type"/>。</param>
        /// <returns>對應的 <see cref="DataType"/> 列舉值。</returns>
        private static DataType MapDataType(Type t)
        {
            return t == typeof(DateTimeOffset) ? DataType.DateTime : Type.GetTypeCode(t) switch
            {
                TypeCode.String => DataType.String,
                >= TypeCode.SByte and <= TypeCode.Decimal => DataType.Number,
                TypeCode.DateTime => DataType.DateTime,
                _ => DataType.Unknow
            };
        }

        /// <summary>
        /// 將 <see cref="SmartTable"/> 轉換為 <see cref="DataTable"/>。
        /// </summary>
        /// <returns>轉換後的 <see cref="DataTable"/> 執行個體。</returns>
        public DataTable ToDataTable()
        {
            DataTable result = new();
            int columnCount = this.ColumnNames.Length;
            for (int i = 0; i < columnCount; i++)
            {
                result.Columns.Add(this.ColumnNames[i], this.DataTypes[i] switch
                {
                    DataType.String => typeof(string),
                    DataType.Number => typeof(decimal),
                    DataType.DateTime => typeof(DateTimeOffset),
                    _ => typeof(object)
                });
            }

            foreach (object[] sourceRow in this.Datas)
            {
                DataRow dataRow = result.NewRow();
                for (int i = 0; i < columnCount; i++)
                {
                    object cell = sourceRow[i];
                    if (cell is null)
                    {
                        dataRow[i] = DBNull.Value;
                        continue;
                    }

                    if (cell is not JsonElement element)
                    {
                        dataRow[i] = cell;
                        continue;
                    }

                    dataRow[i] = this.DataTypes[i] switch
                    {
                        DataType.String => element.GetString(),
                        DataType.Number => element.GetDecimal(),
                        DataType.DateTime => element.GetDateTimeOffset(),
                        _ => DBNull.Value,
                    };
                }
                result.Rows.Add(dataRow);
            }

            return result;
        }
    }

    /// <summary>
    /// 使用的資料類型列舉
    /// </summary>
    public enum DataType
    {
        /// <summary>
        /// 未設定
        /// </summary>
        Unknow,
        /// <summary>
        /// <see langword="string" /> 類型
        /// </summary>
        String,
        /// <summary>
        /// <see langword="decimal" /> 、 <see langword="int" /> 、 <see langword="float" /> 等等任何數字類型
        /// </summary>
        Number,
        /// <summary>
        /// <see cref="System.DateTime" /> 類型
        /// </summary>
        DateTime,
        /// <summary>
        /// <see cref="Array" />&lt;<see langword="string" />&gt;
        /// </summary>
        StringArray,
        /// <summary>
        /// <see cref="Array" />&lt;<see langword="decimal" />&gt; 、
        /// <see cref="Array" />&lt;<see langword="int" />&gt; 、
        /// <see cref="Array" />&lt;<see langword="float" />&gt; 等等任何數字類型的<see cref="T:System.Array" /> 
        /// </summary>
        NumberArray,
        /// <summary>
        /// <see cref="Array" />&lt;<see cref="T:System.DateTime" />&gt;  
        /// </summary>
        DateTimeArray,
        /// <summary>
        /// <see cref="Array" />&lt;<see langword="byte" />&gt; 
        /// </summary>
        LOB
    }
}