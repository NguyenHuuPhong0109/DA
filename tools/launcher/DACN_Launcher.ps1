Add-Type -AssemblyName PresentationFramework, PresentationCore, WindowsBase, System.Windows.Forms

$createdNew = $false
$mutex = New-Object System.Threading.Mutex($true, "Global\DACN_HTQL_Launcher_Mutex", [ref]$createdNew)
if (-not $createdNew) {
    [System.Windows.MessageBox]::Show("Công cụ DACN_HTQL Control đang được mở.", "DACN_HTQL Control", "OK", "Information") | Out-Null
    exit
}

$ProjectRoot = Split-Path -Parent (Split-Path -Parent $PSScriptRoot)
$CloudflaredExe = "C:\Program Files (x86)\cloudflared\cloudflared.exe"
if (-not (Test-Path $CloudflaredExe)) {
    $cmd = Get-Command cloudflared -ErrorAction SilentlyContinue
    if ($cmd) { $CloudflaredExe = $cmd.Source } else { $CloudflaredExe = "cloudflared" }
}

[xml]$xaml = @"
<Window xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
        xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
        Title="DACN_HTQL Control"
        Width="560" Height="375" MinWidth="560" MinHeight="375"
        WindowStartupLocation="CenterScreen"
        ResizeMode="CanMinimize"
        Background="#FFFFFF"
        FontFamily="Segoe UI">
    <Window.Resources>
        <Style TargetType="Button" x:Key="BtnBase">
            <Setter Property="Height" Value="34"/>
            <Setter Property="Padding" Value="14,0"/>
            <Setter Property="FontSize" Value="13"/>
            <Setter Property="FontWeight" Value="SemiBold"/>
            <Setter Property="Cursor" Value="Hand"/>
            <Setter Property="BorderThickness" Value="1"/>
            <Setter Property="Template">
                <Setter.Value>
                    <ControlTemplate TargetType="Button">
                        <Border x:Name="bd" Background="{TemplateBinding Background}"
                                BorderBrush="{TemplateBinding BorderBrush}"
                                BorderThickness="{TemplateBinding BorderThickness}"
                                CornerRadius="6" Padding="{TemplateBinding Padding}">
                            <ContentPresenter HorizontalAlignment="Center" VerticalAlignment="Center"/>
                        </Border>
                        <ControlTemplate.Triggers>
                            <Trigger Property="IsMouseOver" Value="True">
                                <Setter TargetName="bd" Property="Opacity" Value="0.88"/>
                            </Trigger>
                            <Trigger Property="IsEnabled" Value="False">
                                <Setter TargetName="bd" Property="Opacity" Value="0.45"/>
                            </Trigger>
                        </ControlTemplate.Triggers>
                    </ControlTemplate>
                </Setter.Value>
            </Setter>
        </Style>
        <Style TargetType="Button" x:Key="BtnPrimary" BasedOn="{StaticResource BtnBase}">
            <Setter Property="Background" Value="#0F172A"/>
            <Setter Property="BorderBrush" Value="#0F172A"/>
            <Setter Property="Foreground" Value="#FFFFFF"/>
        </Style>
        <Style TargetType="Button" x:Key="BtnWhite" BasedOn="{StaticResource BtnBase}">
            <Setter Property="Background" Value="#FFFFFF"/>
            <Setter Property="BorderBrush" Value="#CBD5E1"/>
            <Setter Property="Foreground" Value="#0F172A"/>
        </Style>
        <Style TargetType="Button" x:Key="BtnDangerOutline" BasedOn="{StaticResource BtnBase}">
            <Setter Property="Background" Value="#FFFFFF"/>
            <Setter Property="BorderBrush" Value="#FECACA"/>
            <Setter Property="Foreground" Value="#B91C1C"/>
        </Style>
        <Style TargetType="Button" x:Key="BtnSm" BasedOn="{StaticResource BtnWhite}">
            <Setter Property="Height" Value="30"/>
            <Setter Property="Padding" Value="10,0"/>
            <Setter Property="FontSize" Value="12"/>
        </Style>
    </Window.Resources>

    <Grid Margin="18">
        <Grid.RowDefinitions>
            <RowDefinition Height="Auto"/>
            <RowDefinition Height="Auto"/>
            <RowDefinition Height="Auto"/>
            <RowDefinition Height="Auto"/>
            <RowDefinition Height="*"/>
        </Grid.RowDefinitions>

        <!-- Thanh trang thai -->
        <Border Grid.Row="0" Background="#F8FAFC" BorderBrush="#E2E8F0" BorderThickness="1" CornerRadius="6" Padding="12,9" Margin="0,0,0,12">
            <Grid>
                <Grid.ColumnDefinitions>
                    <ColumnDefinition Width="*"/>
                    <ColumnDefinition Width="*"/>
                    <ColumnDefinition Width="*"/>
                </Grid.ColumnDefinitions>
                <StackPanel Grid.Column="0" Orientation="Horizontal" VerticalAlignment="Center">
                    <Ellipse x:Name="DotWeb" Width="9" Height="9" Fill="#94A3B8" Margin="0,0,7,0"/>
                    <TextBlock Text="Web (:5000): " Foreground="#475569" FontSize="12"/>
                    <TextBlock x:Name="LblWebStatus" Text="Đã dừng" Foreground="#0F172A" FontWeight="SemiBold" FontSize="12"/>
                </StackPanel>
                <StackPanel Grid.Column="1" Orientation="Horizontal" VerticalAlignment="Center" HorizontalAlignment="Center">
                    <Ellipse x:Name="DotTunnel" Width="9" Height="9" Fill="#94A3B8" Margin="0,0,7,0"/>
                    <TextBlock Text="Tunnel: " Foreground="#475569" FontSize="12"/>
                    <TextBlock x:Name="LblTunnelStatus" Text="Đã dừng" Foreground="#0F172A" FontWeight="SemiBold" FontSize="12"/>
                </StackPanel>
                <StackPanel Grid.Column="2" Orientation="Horizontal" VerticalAlignment="Center" HorizontalAlignment="Right">
                    <Ellipse x:Name="DotSql" Width="9" Height="9" Fill="#94A3B8" Margin="0,0,7,0"/>
                    <TextBlock Text="SQL Server: " Foreground="#475569" FontSize="12"/>
                    <TextBlock x:Name="LblSqlStatus" Text="Đang kiểm tra" Foreground="#0F172A" FontWeight="SemiBold" FontSize="12"/>
                </StackPanel>
            </Grid>
        </Border>

        <!-- Nut dieu khien chinh -->
        <Border Grid.Row="1" Background="#FFFFFF" BorderBrush="#E2E8F0" BorderThickness="1" CornerRadius="6" Padding="12" Margin="0,0,0,12">
            <StackPanel>
                <Grid>
                    <Grid.ColumnDefinitions>
                        <ColumnDefinition Width="*"/>
                        <ColumnDefinition Width="10"/>
                        <ColumnDefinition Width="*"/>
                        <ColumnDefinition Width="10"/>
                        <ColumnDefinition Width="*"/>
                    </Grid.ColumnDefinitions>
                    <Button x:Name="BtnStartAll" Grid.Column="0" Content="Bật hệ thống" Style="{StaticResource BtnPrimary}"/>
                    <Button x:Name="BtnStopAll" Grid.Column="2" Content="Tắt tất cả" Style="{StaticResource BtnDangerOutline}" IsEnabled="False"/>
                    <Button x:Name="BtnReloadWeb" Grid.Column="4" Content="Hot Reload" Style="{StaticResource BtnWhite}" IsEnabled="False"/>
                </Grid>
                <CheckBox x:Name="ChkWatch" Content="Tự động Hot Reload (dotnet watch)" IsChecked="True" Margin="0,10,0,0" FontSize="12" Foreground="#334155" VerticalContentAlignment="Center"/>
            </StackPanel>
        </Border>

        <!-- Duong dan truy cap -->
        <Border Grid.Row="2" Background="#FFFFFF" BorderBrush="#E2E8F0" BorderThickness="1" CornerRadius="6" Padding="12" Margin="0,0,0,12">
            <StackPanel>
                <TextBlock Text="Link Cloudflare (HTTPS)" FontSize="12" FontWeight="SemiBold" Foreground="#475569" Margin="0,0,0,6"/>
                <Grid Margin="0,0,0,10">
                    <Grid.ColumnDefinitions>
                        <ColumnDefinition Width="*"/>
                        <ColumnDefinition Width="6"/>
                        <ColumnDefinition Width="Auto"/>
                        <ColumnDefinition Width="6"/>
                        <ColumnDefinition Width="Auto"/>
                        <ColumnDefinition Width="6"/>
                        <ColumnDefinition Width="Auto"/>
                    </Grid.ColumnDefinitions>
                    <TextBox x:Name="TxtTunnelUrl" Grid.Column="0" Text="Chưa khởi tạo..." IsReadOnly="True" Height="30" Padding="8,0"
                             VerticalContentAlignment="Center" Background="#F8FAFC" BorderBrush="#CBD5E1" BorderThickness="1"
                             FontFamily="Consolas" FontSize="12" Foreground="#0F172A"/>
                    <Button x:Name="BtnCopyTunnel" Grid.Column="2" Content="Copy" Style="{StaticResource BtnSm}" IsEnabled="False"/>
                    <Button x:Name="BtnOpenTunnel" Grid.Column="4" Content="Mở" Style="{StaticResource BtnSm}" IsEnabled="False"/>
                    <Button x:Name="BtnNewLink" Grid.Column="6" Content="Đổi link" Style="{StaticResource BtnSm}" IsEnabled="False"/>
                </Grid>

                <Grid>
                    <Grid.ColumnDefinitions>
                        <ColumnDefinition Width="Auto"/>
                        <ColumnDefinition Width="*"/>
                        <ColumnDefinition Width="Auto"/>
                        <ColumnDefinition Width="6"/>
                        <ColumnDefinition Width="Auto"/>
                    </Grid.ColumnDefinitions>
                    <TextBlock Grid.Column="0" Text="Link nội bộ: " FontSize="12" Foreground="#475569" VerticalAlignment="Center"/>
                    <TextBlock x:Name="TxtLocalUrl" Grid.Column="1" Text="http://127.0.0.1:5000" FontFamily="Consolas" FontSize="12" Foreground="#0F172A" VerticalAlignment="Center"/>
                    <Button x:Name="BtnCopyLocal" Grid.Column="2" Content="Copy" Style="{StaticResource BtnSm}"/>
                    <Button x:Name="BtnOpenLocal" Grid.Column="4" Content="Mở" Style="{StaticResource BtnSm}"/>
                </Grid>
            </StackPanel>
        </Border>

        <!-- Thanh tien ich phu -->
        <Grid Grid.Row="3">
            <Grid.ColumnDefinitions>
                <ColumnDefinition Width="Auto"/>
                <ColumnDefinition Width="*"/>
                <ColumnDefinition Width="Auto"/>
            </Grid.ColumnDefinitions>
            <Button x:Name="BtnReseed" Grid.Column="0" Content="Reseed DB" Style="{StaticResource BtnSm}"/>
            <Button x:Name="BtnToggleLog" Grid.Column="2" Content="Xem Log" Style="{StaticResource BtnSm}"/>
        </Grid>

        <!-- Khung Log -->
        <Border x:Name="LogPanel" Grid.Row="4" Visibility="Collapsed" Margin="0,12,0,0" BorderBrush="#E2E8F0" BorderThickness="1" CornerRadius="6" Padding="8" Background="#F8FAFC">
            <Grid>
                <Grid.RowDefinitions>
                    <RowDefinition Height="Auto"/>
                    <RowDefinition Height="*"/>
                </Grid.RowDefinitions>
                <Grid Grid.Row="0" Margin="0,0,0,6">
                    <StackPanel Orientation="Horizontal">
                        <Button x:Name="BtnTabWeb" Content="Log Web" Style="{StaticResource BtnSm}" Margin="0,0,6,0"/>
                        <Button x:Name="BtnTabCf" Content="Log Cloudflare" Style="{StaticResource BtnSm}"/>
                    </StackPanel>
                    <Button x:Name="BtnClearLog" Content="Xóa log" Style="{StaticResource BtnSm}" HorizontalAlignment="Right"/>
                </Grid>
                <TextBox x:Name="TxtLogWeb" Grid.Row="1" IsReadOnly="True" VerticalScrollBarVisibility="Auto" HorizontalScrollBarVisibility="Auto"
                         TextWrapping="NoWrap" FontFamily="Consolas" FontSize="11" Background="#FFFFFF" BorderBrush="#CBD5E1" Padding="6" Foreground="#0F172A"/>
                <TextBox x:Name="TxtLogCf" Grid.Row="1" Visibility="Collapsed" IsReadOnly="True" VerticalScrollBarVisibility="Auto" HorizontalScrollBarVisibility="Auto"
                         TextWrapping="NoWrap" FontFamily="Consolas" FontSize="11" Background="#FFFFFF" BorderBrush="#CBD5E1" Padding="6" Foreground="#0F172A"/>
            </Grid>
        </Border>
    </Grid>
</Window>
"@

$reader = New-Object System.Xml.XmlNodeReader $xaml
$window = [Windows.Markup.XamlReader]::Load($reader)

$DotWeb         = $window.FindName("DotWeb")
$LblWebStatus   = $window.FindName("LblWebStatus")
$DotTunnel      = $window.FindName("DotTunnel")
$LblTunnelStatus= $window.FindName("LblTunnelStatus")
$DotSql         = $window.FindName("DotSql")
$LblSqlStatus   = $window.FindName("LblSqlStatus")
$BtnStartAll    = $window.FindName("BtnStartAll")
$BtnStopAll     = $window.FindName("BtnStopAll")
$BtnReloadWeb   = $window.FindName("BtnReloadWeb")
$ChkWatch       = $window.FindName("ChkWatch")
$TxtTunnelUrl   = $window.FindName("TxtTunnelUrl")
$BtnCopyTunnel  = $window.FindName("BtnCopyTunnel")
$BtnOpenTunnel  = $window.FindName("BtnOpenTunnel")
$BtnNewLink     = $window.FindName("BtnNewLink")
$TxtLocalUrl    = $window.FindName("TxtLocalUrl")
$BtnCopyLocal   = $window.FindName("BtnCopyLocal")
$BtnOpenLocal   = $window.FindName("BtnOpenLocal")
$BtnReseed      = $window.FindName("BtnReseed")
$BtnToggleLog   = $window.FindName("BtnToggleLog")
$LogPanel       = $window.FindName("LogPanel")
$BtnTabWeb      = $window.FindName("BtnTabWeb")
$BtnTabCf       = $window.FindName("BtnTabCf")
$BtnClearLog    = $window.FindName("BtnClearLog")
$TxtLogWeb      = $window.FindName("TxtLogWeb")
$TxtLogCf       = $window.FindName("TxtLogCf")

$script:WebProc = $null
$script:CfProc = $null
$script:WebQueue = New-Object System.Collections.Concurrent.ConcurrentQueue[string]
$script:CfQueue = New-Object System.Collections.Concurrent.ConcurrentQueue[string]
$script:WebEvents = @()
$script:CfEvents = @()
$script:TunnelUrl = ""
$script:ReseedRunning = $false

$brushGray   = [System.Windows.Media.BrushConverter]::new().ConvertFromString("#94A3B8")
$brushYellow = [System.Windows.Media.BrushConverter]::new().ConvertFromString("#D97706")
$brushGreen  = [System.Windows.Media.BrushConverter]::new().ConvertFromString("#16A34A")
$brushRed    = [System.Windows.Media.BrushConverter]::new().ConvertFromString("#DC2626")

function Set-Indicator($dot, $lbl, [string]$state, [string]$text) {
    $lbl.Text = $text
    switch ($state) {
        "running"  { $dot.Fill = $brushGreen }
        "starting" { $dot.Fill = $brushYellow }
        "error"    { $dot.Fill = $brushRed }
        default    { $dot.Fill = $brushGray }
    }
}

function Append-Log($box, [string]$line) {
    if ([string]::IsNullOrWhiteSpace($line)) { return }
    $box.AppendText("[$((Get-Date).ToString('HH:mm:ss'))] $line`r`n")
    if ($box.Text.Length -gt 60000) {
        $box.Text = $box.Text.Substring($box.Text.Length - 40000)
    }
    $box.ScrollToEnd()
}

function Update-ActionButtons {
    $webAlive = ($null -ne $script:WebProc -and -not $script:WebProc.HasExited)
    $cfAlive  = ($null -ne $script:CfProc -and -not $script:CfProc.HasExited)
    $anyAlive = $webAlive -or $cfAlive

    $BtnStartAll.IsEnabled  = (-not $script:ReseedRunning) -and (-not ($webAlive -and $cfAlive))
    $BtnStopAll.IsEnabled   = (-not $script:ReseedRunning) -and $anyAlive
    $BtnReloadWeb.IsEnabled = (-not $script:ReseedRunning) -and $webAlive
    $BtnNewLink.IsEnabled   = (-not $script:ReseedRunning) -and $cfAlive
    $BtnReseed.IsEnabled    = (-not $script:ReseedRunning)

    $hasUrl = -not [string]::IsNullOrWhiteSpace($script:TunnelUrl)
    $BtnCopyTunnel.IsEnabled = $hasUrl
    $BtnOpenTunnel.IsEnabled = $hasUrl
}

function Kill-ProcessTree([int]$pidToKill) {
    if ($pidToKill -le 0) { return }
    try {
        Start-Process -FilePath "taskkill.exe" -ArgumentList "/PID $pidToKill /T /F" -WindowStyle Hidden -Wait | Out-Null
    } catch {}
}

function Stop-WebServer {
    foreach ($ev in $script:WebEvents) {
        try { Unregister-Event -SubscriptionId $ev.Id -ErrorAction SilentlyContinue } catch {}
    }
    $script:WebEvents = @()
    if ($null -ne $script:WebProc) {
        try {
            if (-not $script:WebProc.HasExited) {
                Kill-ProcessTree $script:WebProc.Id
            }
        } catch {}
        $script:WebProc = $null
    }
    Set-Indicator $DotWeb $LblWebStatus "stopped" "Đã dừng"
    Update-ActionButtons
}

function Stop-Tunnel {
    foreach ($ev in $script:CfEvents) {
        try { Unregister-Event -SubscriptionId $ev.Id -ErrorAction SilentlyContinue } catch {}
    }
    $script:CfEvents = @()
    if ($null -ne $script:CfProc) {
        try {
            if (-not $script:CfProc.HasExited) {
                Kill-ProcessTree $script:CfProc.Id
            }
        } catch {}
        $script:CfProc = $null
    }
    $script:TunnelUrl = ""
    $TxtTunnelUrl.Text = "Chưa khởi tạo..."
    Set-Indicator $DotTunnel $LblTunnelStatus "stopped" "Đã dừng"
    Update-ActionButtons
}

function Clear-Port5000IfOccupied {
    try {
        $conns = Get-NetTCPConnection -LocalPort 5000 -State Listen -ErrorAction SilentlyContinue
        foreach ($c in $conns) {
            $proc = Get-Process -Id $c.OwningProcess -ErrorAction SilentlyContinue
            if ($proc -and ($proc.ProcessName -eq "DACN_HTQL" -or $proc.ProcessName -eq "dotnet")) {
                $script:WebQueue.Enqueue("Phát hiện tiến trình cũ $($proc.ProcessName) (PID $($proc.Id)) đang giữ cổng 5000, đang dọn sạch...")
                Kill-ProcessTree $proc.Id
                Start-Sleep -Milliseconds 400
            }
        }
    } catch {}
}

function Start-WebServer {
    if ($null -ne $script:WebProc -and -not $script:WebProc.HasExited) { return }
    Clear-Port5000IfOccupied

    Set-Indicator $DotWeb $LblWebStatus "starting" "Đang khởi động"
    $useWatch = ($ChkWatch.IsChecked -eq $true)
    $argLine = if ($useWatch) {
        "watch run --non-interactive --project DACN_HTQL --no-launch-profile --urls http://0.0.0.0:5000"
    } else {
        "run --project DACN_HTQL --no-launch-profile --urls http://0.0.0.0:5000"
    }

    $psi = New-Object System.Diagnostics.ProcessStartInfo
    $psi.FileName = "dotnet"
    $psi.Arguments = $argLine
    $psi.WorkingDirectory = $ProjectRoot
    $psi.UseShellExecute = $false
    $psi.CreateNoWindow = $true
    $psi.RedirectStandardOutput = $true
    $psi.RedirectStandardError = $true
    $psi.StandardOutputEncoding = [System.Text.Encoding]::UTF8
    $psi.StandardErrorEncoding = [System.Text.Encoding]::UTF8
    $psi.EnvironmentVariables["TUNNEL_MODE"] = "1"
    $psi.EnvironmentVariables["DisableHttpsRedirection"] = "true"

    $proc = New-Object System.Diagnostics.Process
    $proc.StartInfo = $psi
    $proc.EnableRaisingEvents = $true

    $q = $script:WebQueue
    $e1 = Register-ObjectEvent -InputObject $proc -EventName OutputDataReceived -MessageData $q -Action {
        if ($EventArgs.Data) { $Event.MessageData.Enqueue($EventArgs.Data) }
    }
    $e2 = Register-ObjectEvent -InputObject $proc -EventName ErrorDataReceived -MessageData $q -Action {
        if ($EventArgs.Data) { $Event.MessageData.Enqueue($EventArgs.Data) }
    }
    $script:WebEvents = @($e1, $e2)

    if ($proc.Start()) {
        $proc.BeginOutputReadLine()
        $proc.BeginErrorReadLine()
        $script:WebProc = $proc
        $q.Enqueue("Khởi chạy: dotnet $argLine")
    } else {
        Set-Indicator $DotWeb $LblWebStatus "error" "Lỗi"
    }
    Update-ActionButtons
}

function Start-Tunnel {
    if ($null -ne $script:CfProc -and -not $script:CfProc.HasExited) { return }
    $script:TunnelUrl = ""
    $TxtTunnelUrl.Text = "Đang cấp link..."
    Set-Indicator $DotTunnel $LblTunnelStatus "starting" "Đang khởi động"

    $psi = New-Object System.Diagnostics.ProcessStartInfo
    $psi.FileName = $CloudflaredExe
    $psi.Arguments = "tunnel --protocol http2 --url http://127.0.0.1:5000"
    $psi.WorkingDirectory = $ProjectRoot
    $psi.UseShellExecute = $false
    $psi.CreateNoWindow = $true
    $psi.RedirectStandardOutput = $true
    $psi.RedirectStandardError = $true
    $psi.StandardOutputEncoding = [System.Text.Encoding]::UTF8
    $psi.StandardErrorEncoding = [System.Text.Encoding]::UTF8

    $proc = New-Object System.Diagnostics.Process
    $proc.StartInfo = $psi
    $proc.EnableRaisingEvents = $true

    $q = $script:CfQueue
    $e1 = Register-ObjectEvent -InputObject $proc -EventName OutputDataReceived -MessageData $q -Action {
        if ($EventArgs.Data) { $Event.MessageData.Enqueue($EventArgs.Data) }
    }
    $e2 = Register-ObjectEvent -InputObject $proc -EventName ErrorDataReceived -MessageData $q -Action {
        if ($EventArgs.Data) { $Event.MessageData.Enqueue($EventArgs.Data) }
    }
    $script:CfEvents = @($e1, $e2)

    if ($proc.Start()) {
        $proc.BeginOutputReadLine()
        $proc.BeginErrorReadLine()
        $script:CfProc = $proc
        $q.Enqueue("Khởi chạy: cloudflared tunnel --protocol http2 --url http://127.0.0.1:5000")
    } else {
        Set-Indicator $DotTunnel $LblTunnelStatus "error" "Lỗi"
    }
    Update-ActionButtons
}

function Check-SqlStatus {
    try {
        $info = & sqllocaldb info MSSQLLocalDB 2>$null
        if ($info -match "State:\s+Running") {
            Set-Indicator $DotSql $LblSqlStatus "running" "Đang chạy"
            return
        }
        $svc = Get-Service *SQL* -ErrorAction SilentlyContinue | Where-Object { $_.Name -match "^MSSQL" -and $_.Status -eq "Running" }
        if ($svc) {
            Set-Indicator $DotSql $LblSqlStatus "running" "Đang chạy"
        } else {
            Set-Indicator $DotSql $LblSqlStatus "stopped" "Đã dừng"
        }
    } catch {
        Set-Indicator $DotSql $LblSqlStatus "error" "Lỗi"
    }
}

$copyTimer = New-Object System.Windows.Threading.DispatcherTimer
$copyTimer.Interval = [TimeSpan]::FromSeconds(2)
$script:CopyTargetBtn = $null
$copyTimer.Add_Tick({
    $copyTimer.Stop()
    if ($null -ne $script:CopyTargetBtn) {
        $script:CopyTargetBtn.Content = "Copy"
        $script:CopyTargetBtn = $null
    }
})

function Copy-WithFeedback($btn, [string]$text) {
    if ([string]::IsNullOrWhiteSpace($text)) { return }
    [System.Windows.Clipboard]::SetText($text)
    if ($null -ne $script:CopyTargetBtn) { $script:CopyTargetBtn.Content = "Copy" }
    $btn.Content = "Đã copy"
    $script:CopyTargetBtn = $btn
    $copyTimer.Stop()
    $copyTimer.Start()
}

$uiTimer = New-Object System.Windows.Threading.DispatcherTimer
$uiTimer.Interval = [TimeSpan]::FromMilliseconds(150)
$uiTimer.Add_Tick({
    $line = $null
    while ($script:WebQueue.TryDequeue([ref]$line)) {
        Append-Log $TxtLogWeb $line
        if ($line -match "Now listening on:") {
            Set-Indicator $DotWeb $LblWebStatus "running" "Đang chạy"
        } elseif ($line -match "Unhandled exception|Application startup exception|Failed to bind to address") {
            Set-Indicator $DotWeb $LblWebStatus "error" "Lỗi"
        }
    }
    while ($script:CfQueue.TryDequeue([ref]$line)) {
        Append-Log $TxtLogCf $line
        if ($line -match "(https://[a-zA-Z0-9-]+\.trycloudflare\.com)") {
            $script:TunnelUrl = $Matches[1]
            $TxtTunnelUrl.Text = $script:TunnelUrl
            Update-ActionButtons
        }
        if ($line -match "Registered tunnel connection") {
            Set-Indicator $DotTunnel $LblTunnelStatus "running" "Đang chạy"
        }
    }
    if ($null -ne $script:WebProc -and $script:WebProc.HasExited -and $LblWebStatus.Text -ne "Đã dừng") {
        Set-Indicator $DotWeb $LblWebStatus "stopped" "Đã dừng"
        Update-ActionButtons
    }
    if ($null -ne $script:CfProc -and $script:CfProc.HasExited -and $LblTunnelStatus.Text -ne "Đã dừng") {
        Set-Indicator $DotTunnel $LblTunnelStatus "stopped" "Đã dừng"
        Update-ActionButtons
    }
})
$uiTimer.Start()

$sqlTimer = New-Object System.Windows.Threading.DispatcherTimer
$sqlTimer.Interval = [TimeSpan]::FromSeconds(5)
$sqlTimer.Add_Tick({ Check-SqlStatus })
$sqlTimer.Start()

$BtnStartAll.Add_Click({
    Start-WebServer
    Start-Tunnel
})

$BtnStopAll.Add_Click({
    Stop-WebServer
    Stop-Tunnel
})

$BtnReloadWeb.Add_Click({
    Stop-WebServer
    Start-WebServer
})

$BtnNewLink.Add_Click({
    Stop-Tunnel
    Start-Tunnel
})

$BtnCopyTunnel.Add_Click({ Copy-WithFeedback $BtnCopyTunnel $script:TunnelUrl })
$BtnOpenTunnel.Add_Click({
    if (-not [string]::IsNullOrWhiteSpace($script:TunnelUrl)) {
        Start-Process $script:TunnelUrl
    }
})
$BtnCopyLocal.Add_Click({ Copy-WithFeedback $BtnCopyLocal $TxtLocalUrl.Text })
$BtnOpenLocal.Add_Click({ Start-Process $TxtLocalUrl.Text })

$BtnToggleLog.Add_Click({
    if ($LogPanel.Visibility -eq "Collapsed") {
        $LogPanel.Visibility = "Visible"
        $window.Height = 610
        $BtnToggleLog.Content = "Ẩn Log"
    } else {
        $LogPanel.Visibility = "Collapsed"
        $window.Height = 375
        $BtnToggleLog.Content = "Xem Log"
    }
})

$BtnTabWeb.Add_Click({
    $TxtLogWeb.Visibility = "Visible"
    $TxtLogCf.Visibility = "Collapsed"
})
$BtnTabCf.Add_Click({
    $TxtLogWeb.Visibility = "Collapsed"
    $TxtLogCf.Visibility = "Visible"
})
$BtnClearLog.Add_Click({
    if ($TxtLogWeb.Visibility -eq "Visible") { $TxtLogWeb.Clear() } else { $TxtLogCf.Clear() }
})

$BtnReseed.Add_Click({
    $ans = [System.Windows.MessageBox]::Show("Xóa dữ liệu cũ và tạo lại DB kiểm thử mẫu?", "Xác nhận Reseed DB", "YesNo", "Question")
    if ($ans -ne "Yes") { return }

    $wasWebRunning = ($null -ne $script:WebProc -and -not $script:WebProc.HasExited)
    if ($wasWebRunning) { Stop-WebServer }

    $script:ReseedRunning = $true
    Update-ActionButtons
    $script:WebQueue.Enqueue("Đang chạy --reseed cơ sở dữ liệu...")

    $psi = New-Object System.Diagnostics.ProcessStartInfo
    $psi.FileName = "dotnet"
    $psi.Arguments = "run --project DACN_HTQL -- --reseed"
    $psi.WorkingDirectory = $ProjectRoot
    $psi.UseShellExecute = $false
    $psi.CreateNoWindow = $true
    $psi.RedirectStandardOutput = $true
    $psi.RedirectStandardError = $true
    $psi.StandardOutputEncoding = [System.Text.Encoding]::UTF8
    $psi.StandardErrorEncoding = [System.Text.Encoding]::UTF8

    $proc = New-Object System.Diagnostics.Process
    $proc.StartInfo = $psi
    $proc.EnableRaisingEvents = $true

    $q = $script:WebQueue
    $r1 = Register-ObjectEvent -InputObject $proc -EventName OutputDataReceived -MessageData $q -Action {
        if ($EventArgs.Data) { $Event.MessageData.Enqueue($EventArgs.Data) }
    }
    $r2 = Register-ObjectEvent -InputObject $proc -EventName ErrorDataReceived -MessageData $q -Action {
        if ($EventArgs.Data) { $Event.MessageData.Enqueue($EventArgs.Data) }
    }
    $proc.Start() | Out-Null
    $proc.BeginOutputReadLine()
    $proc.BeginErrorReadLine()

    $reseedTimer = New-Object System.Windows.Threading.DispatcherTimer
    $reseedTimer.Interval = [TimeSpan]::FromMilliseconds(200)
    $reseedTimer.Tag = @{ Proc = $proc; Evs = @($r1, $r2); RestartWeb = $wasWebRunning }
    $reseedTimer.Add_Tick({
        param($sender, $e)
        $ctx = $sender.Tag
        if ($ctx.Proc.HasExited) {
            $sender.Stop()
            foreach ($ev in $ctx.Evs) {
                try { Unregister-Event -SubscriptionId $ev.Id -ErrorAction SilentlyContinue } catch {}
            }
            $code = $ctx.Proc.ExitCode
            $script:ReseedRunning = $false
            Update-ActionButtons
            if ($code -eq 0) {
                $script:WebQueue.Enqueue("Reseed DB thành công.")
                [System.Windows.MessageBox]::Show("Đã tạo lại dữ liệu mẫu thành công!", "Reseed DB", "OK", "Information") | Out-Null
            } else {
                $script:WebQueue.Enqueue("Reseed DB thất bại (mã lỗi $code).")
                [System.Windows.MessageBox]::Show("Reseed DB thất bại (mã lỗi $code). Kiểm tra Log Web.", "Reseed DB", "OK", "Error") | Out-Null
            }
            if ($ctx.RestartWeb) { Start-WebServer }
        }
    })
    $reseedTimer.Start()
})

$window.Add_Closing({
    $uiTimer.Stop()
    $sqlTimer.Stop()
    Stop-WebServer
    Stop-Tunnel
    try { $mutex.ReleaseMutex() } catch {}
    $mutex.Dispose()
})

Check-SqlStatus
Update-ActionButtons
$window.ShowDialog() | Out-Null
