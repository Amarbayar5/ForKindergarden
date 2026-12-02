/* ============================================================
   ТОО СУРАХ — Цэцэрлэгийн насны хүүхдэд зориулсан апп
   Мэдээллийн сан : kindergarden
   LocalDB        : (localdb)\MSSQLLocalDB
   ------------------------------------------------------------
   Энэ файлыг SSMS дээр нээж Run хийх эсвэл
   програмыг ажиллуулахад автоматаар гүйцэтгэгдэнэ.
   ============================================================ */

/* ---------- 1. Тоо ба монгол үг ---------- */
IF OBJECT_ID(N'dbo.Numbers', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Numbers
    (
        Number INT          NOT NULL CONSTRAINT PK_Numbers PRIMARY KEY,
        Word   NVARCHAR(40) NOT NULL
    );
END
GO

/* ---------- 2. Тоглолтын оноо ---------- */
IF OBJECT_ID(N'dbo.GameResults', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.GameResults
    (
        ResultID   INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_GameResults PRIMARY KEY,
        PlayerName NVARCHAR(60)  NOT NULL,
        Activity   NVARCHAR(40)  NOT NULL,
        Score      INT           NOT NULL,
        Total      INT           NOT NULL,
        PlayedAt   DATETIME2(0)  NOT NULL CONSTRAINT DF_GameResults_PlayedAt DEFAULT (SYSDATETIME())
    );
END
GO

/* ============================================================
   ЖИШЭЭ ӨГӨГДӨЛ
   ============================================================ */

/* ---------- 1-20 хүртэл тоо ---------- */
IF NOT EXISTS (SELECT 1 FROM dbo.Numbers)
BEGIN
    INSERT INTO dbo.Numbers (Number, Word) VALUES
        (1,  N'нэг'),
        (2,  N'хоёр'),
        (3,  N'гурав'),
        (4,  N'дөрөв'),
        (5,  N'тав'),
        (6,  N'зургаа'),
        (7,  N'долоо'),
        (8,  N'найм'),
        (9,  N'ес'),
        (10, N'арав'),
        (11, N'арван нэг'),
        (12, N'арван хоёр'),
        (13, N'арван гурав'),
        (14, N'арван дөрөв'),
        (15, N'арван тав'),
        (16, N'арван зургаа'),
        (17, N'арван долоо'),
        (18, N'арван найм'),
        (19, N'арван ес'),
        (20, N'хорь');
END
GO

/* ---------- Жишээ оноо ---------- */
IF NOT EXISTS (SELECT 1 FROM dbo.GameResults)
BEGIN
    INSERT INTO dbo.GameResults (PlayerName, Activity, Score, Total, PlayedAt) VALUES
        (N'Ану',      N'Нэмэх · Хасах', 9, 10, DATEADD(DAY, -2, GETDATE())),
        (N'Тэмүүлэн', N'Дүрс тоолох',   8, 10, DATEADD(DAY, -1, GETDATE())),
        (N'Сарнай',   N'Тоог холбох',   6, 6,  GETDATE());
END
GO
