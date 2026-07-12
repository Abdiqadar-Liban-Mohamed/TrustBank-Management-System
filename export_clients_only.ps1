param(
    [string]$OutputPath = $(Join-Path (Get-Location) 'customers_clients_only.csv')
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
    a.Status AS AccountStatus
FROM Users u
LEFT JOIN Accounts a ON a.FullName = u.FullName
WHERE u.Role = 'Client'
ORDER BY u.FullName, u.UserName;
'@

$dt = New-Object System.Data.DataTable
$conn = New-Object System.Data.SqlClient.SqlConnection $cs
$da = New-Object System.Data.SqlClient.SqlDataAdapter($q, $conn)
[void]$da.Fill($dt)

$dt | Export-Csv -NoTypeInformation -Encoding UTF8 -Path $OutputPath

Write-Output ("Rows: {0}. Saved: {1}" -f $dt.Rows.Count, $OutputPath)

