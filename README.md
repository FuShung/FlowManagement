# FlowManagement 組件說明

## 組件簡介
FlowManagement 是一套用於流程自動化、狀態機管理的 C# 組件，支援多流程、多步驟、作業分支、事件監控與執行緒管理。

---

## 主要類別結構

- **FlowBase**：流程基底類別，定義流程名稱、作業（Work）註冊與執行、狀態管理。
- **FlowThread**：流程管理器，負責多流程的啟動、停止、掃描與事件分派，支援高效能喚醒與資源釋放。
- **FlowVar**：流程作業執行單元，封裝步驟、狀態、完成判斷。
- **FlowStep**：單一流程步驟，紀錄狀態、描述與計時。
- **NameProvider**：名稱包裝器，簡化流程、作業名稱傳遞。

---

## 基本用法

### 1. 定義流程與 FlowWorkAttribute 用法

`FlowWorkAttribute` 用於標註流程類別（FlowBase）中的作業方法，讓系統自動註冊該方法為流程作業（Work）。

#### 語法
```csharp
[FlowWork("作業名稱", 步驟數)]
private void 作業方法(FlowVar var) { ... }
```

- **作業名稱**（string work）：此流程作業的唯一名稱，必填，建議用英文或有意義的識別字串。
- **步驟數**（int stepCount）：此作業的步驟分支數，預設為 3，可依需求調整。

#### 範例
```csharp
public class MyFlow : FlowBase
{
    public MyFlow(string name) : base(name) { }

    // 定義一個名稱為 WorkA、步驟數為 2 的作業
    [FlowWork("WorkA", 2)]
    private void WorkA(FlowVar var)
    {
        switch (var[0]?.Status)
        {
            case "0":
                var.ChangeStep0("1", "啟動");
                break;
            case "1":
                var.Complete("完成");
                break;
        }
    }
}
```

#### 使用說明
- 只要在 FlowBase 派生類別內部方法加上 `[FlowWork("名稱", 步驟數)]`，系統會自動註冊該方法為流程作業。
- 方法簽名必須為 `void 方法名(FlowVar var)`。
- 每個作業對應一個 FlowVar 實例，僅能於該方法內部或單獨使用。
- 可用 `StartWork("作業名稱")` 啟動對應作業。

### 2. 管理流程
```csharp
var thread = new FlowThread();
var flow = new MyFlow("流程A");
thread.AddFlow(flow);
thread.Start();
thread.StartFlow("流程A");
```

### 3. 監控事件
```csharp
thread.ChangeStepEvent += (t, info) =>
{
    Console.WriteLine($"[{info.Flow?.Name}] {info.Step?.Index} {info.Status} {info.Description}");
};
```

### 4. 停止與釋放
```csharp
thread.Stop();
thread.Dispose();
```

---

## 進階特性
- 支援多流程同時執行與動態增刪
- 流程/作業/步驟皆可自訂狀態與描述
- 事件機制可串接日誌、UI、監控等外部系統
- 執行緒管理，閒置時不佔用 CPU資源

---

## 注意事項
- FlowVar 僅能於對應 Work 內部或單獨使用，避免外部誤用造成邏輯錯亂
- FlowThread/FlowBase 需正確 Dispose 以釋放資源
- 若需高階流程控制（如依賴、條件分支），可自行擴充 FlowBase

---

## 參考
- 範例與單元測試請見 FlowManagement.UnitTest 專案
- 詳細 API 請參閱各類別 XML 註解
