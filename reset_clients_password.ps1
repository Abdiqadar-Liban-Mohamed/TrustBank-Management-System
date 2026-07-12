param(
    [string]$NewPassword = "client123"
)

$cs = "Data Source=(localdb)\MSSQLLocalDB;Initial Catalog=TrustBank;Integrated Security=True;"
$conn = New-Object System.Data.SqlClient.SqlConnection $cs
$conn.Open()

function ExecScalar([string]$sql, [hashtable]$params = @{})
{
    $cmd = $conn.CreateCommand()
    $cmd.CommandText = $sql
    foreach ($k in $params.Keys) {
        $null = $cmd.Parameters.Add($k, [System.Data.SqlDbType]::NVarChar, 50)
        $cmd.Parameters[$k].Value = $params[$k]
    }
    return $cmd.ExecuteScalar()
}

function ExecNonQuery([string]$sql, [hashtable]$params = @{})
{
    $cmd = $conn.CreateCommand()
    $cmd.CommandText = $sql
    foreach ($k in $params.Keys) {
        $null = $cmd.Parameters.Add($k, [System.Data.SqlDbType]::NVarChar, 50)
        $cmd.Parameters[$k].Value = $params[$k]
    }
    return $cmd.ExecuteNonQuery()
}

$before = [int](ExecScalar "SELECT COUNT(1) FROM Users WHERE Role='Client'")
$rows = ExecNonQuery "UPDATE Users SET PasswordHash=@p WHERE Role='Client'" @{ "@p" = $NewPassword }
$after = [int](ExecScalar "SELECT COUNT(1) FROM Users WHERE Role='Client' AND PasswordHash=@p" @{ "@p" = $NewPassword })

$usersCmd = $conn.CreateCommand()
$usersCmd.CommandText = "SELECT UserName, FullName FROM Users WHERE Role='Client' ORDER BY FullName, UserName"
$r = New-Object System.Collections.Generic.List[string]
try {
    $reader = $usersCmd.ExecuteReader()
    while ($reader.Read()) {
        $u = $reader["UserName"]
        if ($u -eq $null -or $u -eq [System.DBNull]::Value) { $u = "" } else { $u = $u.ToString() }
        $f = $reader["FullName"]
        if ($f -eq $null -or $f -eq [System.DBNull]::Value) { $f = "" } else { $f = $f.ToString() }
        $r.Add("$u | $f")
    }
} finally {
    if ($reader) { $reader.Close() }
}

$conn.Close()

Write-Output ("Client rows: {0} updated: {1} matches: {2}" -f $before, $rows, $after)
foreach ($line in $r) { Write-Output $line }

