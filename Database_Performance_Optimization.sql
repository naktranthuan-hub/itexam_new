-- =============================================
-- Performance Optimization for tblTaiLieuLink
-- =============================================
-- Run these SQL commands to create indexes for better query performance

-- Index for the main query in getListTaiLieu
-- Covers: TenGV, show, TypeOfLink (most selective columns)
CREATE NONCLUSTERED INDEX IX_tblTaiLieuLink_Performance 
ON dbo.tblTaiLieuLink(TenGV, show, TypeOfLink)
INCLUDE (email, Mon, DisplayText, UrlLink, fileId, Lop, expireDate, MatKhau)
GO

-- Index for UrlLink lookups (used in CopyToModel cache)
CREATE NONCLUSTERED INDEX IX_tblTaiLieuLink_UrlLink
ON dbo.tblTaiLieuLink(UrlLink)
INCLUDE (DisplayText)
GO

-- Index for TypeOfLink lookups (used in getListDungChung, getListMon)
CREATE NONCLUSTERED INDEX IX_tblTaiLieuLink_TypeOfLink
ON dbo.tblTaiLieuLink(TypeOfLink)
INCLUDE (DisplayText, UrlLink, Mon)
GO

-- =============================================
-- Verify indexes
-- =============================================
-- Check if indexes exist
SELECT 
    i.name AS IndexName,
    OBJECT_NAME(i.object_id) AS TableName,
    COL_NAME(ic.object_id, ic.column_id) AS ColumnName,
    ic.key_ordinal AS ColumnOrder,
    i.type_desc AS IndexType
FROM sys.indexes i
INNER JOIN sys.index_columns ic 
    ON i.object_id = ic.object_id AND i.index_id = ic.index_id
WHERE OBJECT_NAME(i.object_id) = 'tblTaiLieuLink'
    AND i.name LIKE 'IX_tblTaiLieuLink%'
ORDER BY i.name, ic.key_ordinal
GO
