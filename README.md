# 🚀 `SmartTable` (OraSmart.Table)

`SmartTable` 是一個專為 .NET 環境設計的高效能資料包裝格式。其核心目標在於**極小化資料交握時的傳輸量**，透過 Metadata 與 Data 分離的緊湊結構，解決傳統 JSON 在大量數據傳輸時產生的冗餘問題。

## 🌟 核心特性 (Core Features)

* **傳輸量極小化 (Payload Reduction)**：專攻**常用結構化數據**的交握。將重複的欄位名稱抽離，實測可降低 60%~90% 的 Token 消耗與網路頻寬佔用。
* **常用型別硬核對映**：針對企業最頻繁使用的 **String、Number (decimal/int)、DateTimeOffset** 進行傳輸優化，確保在體積縮減的同時，數據精度不失真。
* **時區安全交握 (Timezone Safe)**：統一採用 `DateTimeOffset` 作為傳輸標準，避免資料在不同時區的伺服器間傳遞時產生時間偏誤。
* **WinForm 相容性**：內建 `ToDataTable()` 轉換路徑，確保傳輸後的數據能無縫對接 `DataGridView` 等標準 UI 控制項。
* **防禦性讀取邏輯**：核心 `CreateAsync` 具備自動偵測機制，優先執行非同步 IO 讀取，並穩定向下相容所有 `IDataReader` 實作。
---

## 🛠️ 快速上手

### 1. 建立端點 (後端)

建議使用底線命名以區分標準查詢，強調 Low-Token 特性。

```csharp
// Endpoint: /api/low_token_query
[HttpGet("low_token_query")]
public async Task<ActionResult<SmartTable>> GetDataTable(string sql)
{
    using var reader = await _dbService.ExecuteReaderAsync(sql);
    var smartTable = await SmartTable.CreateAsync(reader);
    return Ok(smartTable);
}

```

### 2.資料還原 (前端 WinForm)

```csharp
SmartTable table = JsonSerializer.Deserialize<SmartTable>(jsonResponse);
// 轉回 DataTable，會自動處理 JsonElement 的轉型與 DateTimeOffset
// 轉回 DataTable，會自動處理時區與 JSON 元素轉型
dataGridView1.DataSource = table.ToDataTable();
```

---

## 📊 效能表現(1,000 Rows x 10 Columns)

| 格式       | 估計 Token 數 | 結構特點                       |
|------------|---------------|--------------------------------|
| 標準 JSON  | ~85,000       | 重複攜帶欄位名稱 (Key-Value)   |
| `SmartTable` | ~12,000       | 欄位名稱僅出現一次，數據純量化 |

---

## 🛡️ 技術細節

為了達成極限降低傳輸量的目標，`SmartTable` 僅針對 「扁平化常用數據」 設計：

### 型別映射優化 (MapDataType)

採用了三元運算子結合 `TypeCode` 的極限優化路徑，確保 `DateTimeOffset` 的處理效能：

```csharp
private static DataType MapDataType(Type t) =>
    t == typeof(DateTimeOffset) ? DataType.DateTime :
    Type.GetTypeCode(t) switch
    {
        TypeCode.String => DataType.String,
        >= TypeCode.SByte and <= TypeCode.Decimal => DataType.Number,
        TypeCode.DateTime => DataType.DateTime,
        _ => DataType.Unknow
    };

```

### 約束說明
- **結構化數據**:✅ **支援**，二維表格
- **LOB (大型物件)**:❌ **不支援**，BLOB/CLOB 等非文字或超大型二進位資料不在此傳輸協議範圍內。
- **複雜嵌套物件**:❌ **不支援**，為保持低 Token 消耗，不處理階層式 JSON 物件。              

---

## 📝 結語

`SmartTable` 的核心價值僅在於**「降低資料交握時的傳輸載重」**。它是在頻寬受限、Token 成本敏感（如 LLM 對接）或大數據分頁傳輸場景下，針對常用數據類型所提出的特化解決方案。

---
