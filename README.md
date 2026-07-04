# Steam Matchmaker (遊戲夥伴配對系統)

這是一個基於 ASP.NET Core MVC 開發的遊戲社群平台，串接 Steam 官方 API，透過大數據演算法為玩家尋找遊戲品味相近的靈魂伴侶。

# 核心技術與亮點 (Tech Stack)
1. 後端架構： C#, ASP.NET Core MVC, Entity Framework Core (Code-First)
2. 前端介面： Bootstrap 5, AJAX (Select2 動態搜尋), HTML/CSS (日式無印風 UI/UX)
3. 資料庫： SQL Server
4. 第三方介接： Steam OpenID SSO 單一登入、Steam Web API (抓取遊戲庫)
5. 核心演算法： 實作 Jaccard 相似度加權計分 (配對系統)、協同過濾 (客製化推薦)

# 如何在本地端運行 (How to Run)
1. 確保已安裝 .NET 10 SDK 與 SQL Server。
2. 複製此專案：`git clone https://github.com/mina-9214/SteamMatchmaker.git`
3. 申請 Steam Web API Key，並填入 `appsettings.json` 的 `ApplicationKey` 欄位。
4. 打開「套件管理員主控台 (PMC)」輸入 `Update-Database` 建立本地資料庫。
5. 按下 F5 啟動專案！
