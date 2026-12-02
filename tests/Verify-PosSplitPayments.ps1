param([string]$BuildDirectory = (Join-Path $PSScriptRoot '..\bin\PaymentVerification'))
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Windows.Forms
$build = (Resolve-Path $BuildDirectory).Path
$assembly = [Reflection.Assembly]::LoadFrom((Join-Path $build 'CodeNect System Alliance.exe'))
$flags = [Reflection.BindingFlags]'Instance,Public,NonPublic'
$form = [Activator]::CreateInstance($assembly.GetType('CodeNect_System_Alliance.frmPOS_System'))
function Get-Field($name) {
    $field = $form.GetType().GetField($name, $flags)
    if ($null -ne $field) { return $field.GetValue($form) }
    return $form.GetType().GetProperty($name, $flags).GetValue($form, $null)
}
function Set-Field($name, $value) { $form.GetType().GetField($name, $flags).SetValue($form, $value) }
function Invoke-Form($name) { $form.GetType().GetMethod($name, $flags).Invoke($form, @()) | Out-Null }
function Assert-Equal($actual, $expected, $case) {
    if ($actual -ne $expected) { throw "$case : expected $expected, got $actual" }
    Write-Output "PASS: $case"
}
try {
    Invoke-Form 'SetupGrid'
    $cart = Get-Field 'dgvCart'
    $null = $cart.Rows.Add('test', 'Test product', '1', [decimal]1255, 1, [decimal]1255, 10)
    Invoke-Form 'ComputeTotal'
    Assert-Equal (Get-Field 'finalTotal') ([decimal]1255) 'VAT-inclusive sale retains its full total'

    $input = Get-Field 'txtAmountInput'
    $input.Text = '1000.00'
    Assert-Equal (Get-Field 'totalPaid') ([decimal]0) 'Typing cash does not record a payment'
    Assert-Equal ((Get-Field 'lblRemainingBalance').Text) '1,255.00' 'Uncommitted cash does not reduce the balance'
    $input.Clear()

    # Model the state after successful cash persistence, then after verified online payment.
    Set-Field 'cashAmount' ([decimal]1000)
    Set-Field 'totalPaid' ([decimal]1000)
    Invoke-Form 'RefreshDisplay'
    Assert-Equal ((Get-Field 'lblRemainingBalance').Text) '255.00' 'Cash-first partial payment leaves the online portion'
    Set-Field 'onlineAmount' ([decimal]255)
    Set-Field 'totalPaid' ([decimal]1255)
    Invoke-Form 'RefreshDisplay'
    Assert-Equal (Get-Field 'paymentMethod') 'Split Payment (Cash + Online)' 'Cash-first split is identified'
    Assert-Equal ((Get-Field 'lblRemainingBalance').Visible) $false 'Fully paid split has no outstanding balance'
    Assert-Equal ((Get-Field 'rtbReceipt').Text.Contains('Cash Paid:')) $true 'Receipt includes the cash portion'
    Assert-Equal ((Get-Field 'rtbReceipt').Text.Contains('Online Paid:')) $true 'Receipt includes the online portion'
    Assert-Equal $cart.ReadOnly $true 'Paid cart cannot be edited'

    Set-Field 'cashAmount' ([decimal]0)
    Set-Field 'onlineAmount' ([decimal]120.54)
    Set-Field 'totalPaid' ([decimal]120.54)
    Invoke-Form 'RefreshDisplay'
    Assert-Equal ((Get-Field 'lblRemainingBalance').Text) '1,134.46' 'Online-first partial payment leaves the cash portion'
    Set-Field 'cashAmount' ([decimal]1134.46)
    Set-Field 'totalPaid' ([decimal]1255)
    Set-Field 'cashChange' ([decimal]65.54)
    Invoke-Form 'RefreshDisplay'
    Assert-Equal ((Get-Field 'lblChange').Text) '65.54' 'Cash change is preserved on a completed split'
    Assert-Equal ((Get-Field 'Label6').Text) 'Cash + Online' 'Payment mode display shows both methods'

    Set-Field 'isVATExempt' $true
    Invoke-Form 'ComputeTotal'
    Assert-Equal (Get-Field 'finalTotal') ([decimal]1120.54) 'VAT-exempt total removes VAT'
} finally {
    $form.Dispose()
}
