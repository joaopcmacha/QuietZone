# QuietZone

## Line endings
- Every text file in this repo uses **CRLF**. Never leave LF-only or mixed line endings. The Write/Edit tools can produce LF, so normalize every file you create or edit.
- Keep the file's UTF-8 BOM exactly as it was (most `.cs` and `.sln` files have one). `File.ReadAllText` drops the BOM, so check the first bytes before writing.
- Never convert binary files (`.ico`, `.pdf`, images).

Normalize one file (PowerShell):

```powershell
$p = '<absolute path>'
$b = [IO.File]::ReadAllBytes($p)
$bom = $b.Length -ge 3 -and $b[0] -eq 0xEF -and $b[1] -eq 0xBB -and $b[2] -eq 0xBF
$t = [IO.File]::ReadAllText($p)
$n = $t -replace "`r?`n", "`r`n"
if ($n -ne $t) { [IO.File]::WriteAllText($p, $n, (New-Object Text.UTF8Encoding($bom))) }
```

Verify: `git ls-files --eol | grep -E 'w/(lf|mixed)'` prints nothing, and `git diff --stat` shows only the lines you meant to change.
