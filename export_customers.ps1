param(
    [string]$OutputPath = $(Join-Path (Get-Location) 'customers_full.csv')
)

$cs = 'Data Source=(localdb)\MSSQLLocalDB;Initial Catalog=TrustBank;Integrated Security=True;'
$q = @'
SELECT
    u.UserName,
    u.FullName,
    u.Role,
    u.CreatedAt AS UserCreatedAt,
    a.AccountNumber,
    a.AccountType,
    a.Balance,
    a.Status,
    MAX(t.CreatedAt) AS LastTransactionAt,
    COUNT(t.Id) AS TransactionCount,
    SUM(CASE WHEN t.Status = 'Pending' THEN 1 ELSE 0 END) AS PendingCount
FROM Users u
LEFT JOIN Accounts a ON a.FullName = u.FullName
LEFT JOIN Transactions t ON t.AccountNumber = a.AccountNumber
WHERE u.Role = 'Client'
GROUP BY
    u.UserName, u.FullName, u.Role, u.CreatedAt,
    a.AccountNumber, a.AccountType, a.Balance, a.Status
ORDER BY u.FullName, a.AccountNumber;
'@

$dt = New-Object System.Data.DataTable
$conn = New-Object System.Data.SqlClient.SqlConnection $cs
$da = New-Object System.Data.SqlClient.SqlDataAdapter($q, $conn)

[void]$da.Fill($dt)
$dt | Export-Csv -NoTypeInformation -Encoding UTF8 -Path $OutputPath

Write-Output ("Rows: {0}. Saved: {1}" -f $dt.Rows.Count, $OutputPath)

