import io

# ---------------- AppSettings ----------------
p = 'src/DesktopFX/Models/AppSettings.cs'
s = io.open(p, encoding='utf-8').read()

old = '''    /// <summary>专注模式时长(分钟),15/25/45/60。</summary>
    public int FocusMinutes { get; set; } = 25;
'''
new = '''    /// <summary>专注模式时长(分钟),15/25/45/60。</summary>
    public int FocusMinutes { get; set; } = 25;

    /// <summary>久坐提醒。</summary>
    public bool SedentaryReminderEnabled { get; set; } = false;

    public int SedentaryIntervalMinutes { get; set; } = 45;

    /// <summary>喝水提醒。</summary>
    public bool WaterReminderEnabled { get; set; } = false;

    public int WaterIntervalMinutes { get; set; } = 60;
'''
assert old in s, 'appsettings reminders'
s = s.replace(old, new, 1)

old = '''        FocusMinutes = other.FocusMinutes;
        PauseOnLock = other.PauseOnLock;'''
new = '''        FocusMinutes = other.FocusMinutes;
        SedentaryReminderEnabled = other.SedentaryReminderEnabled;
        SedentaryIntervalMinutes = other.SedentaryIntervalMinutes;
        WaterReminderEnabled = other.WaterReminderEnabled;
        WaterIntervalMinutes = other.WaterIntervalMinutes;
        PauseOnLock = other.PauseOnLock;'''
assert old in s, 'copyfrom reminders'
s = s.replace(old, new, 1)
io.open(p, 'w', encoding='utf-8', newline='').write(s)

# ---------------- SettingsStore ----------------
p = 'src/DesktopFX/Models/SettingsStore.cs'
s = io.open(p, encoding='utf-8').read()
old = '''        if (s.FocusMinutes != 15 && s.FocusMinutes != 25 && s.FocusMinutes != 45 && s.FocusMinutes != 60)
        {
            s.FocusMinutes = 25;
        }
'''
new = '''        if (s.FocusMinutes != 15 && s.FocusMinutes != 25 && s.FocusMinutes != 45 && s.FocusMinutes != 60)
        {
            s.FocusMinutes = 25;
        }
        if (s.SedentaryIntervalMinutes < 5 || s.SedentaryIntervalMinutes > 240) s.SedentaryIntervalMinutes = 45;
        if (s.WaterIntervalMinutes < 5 || s.WaterIntervalMinutes > 240) s.WaterIntervalMinutes = 60;
'''
assert old in s, 'store reminders'
s = s.replace(old, new, 1)
io.open(p, 'w', encoding='utf-8', newline='').write(s)

# ---------------- EffectHost ----------------
p = 'src/DesktopFX/Services/EffectHost.cs'
s = io.open(p, encoding='utf-8').read()

old = '''    private string _shutdownLastTriggerKey = string.Empty;
'''
new = '''    private string _shutdownLastTriggerKey = string.Empty;
    private DateTime _nextSedentaryUtc;
    private DateTime _nextWaterUtc;
'''
assert old in s, 'host reminder fields'
s = s.replace(old, new, 1)

old = '''    /// <summary>距离实际关机还剩多久。</summary>
    public TimeSpan ShutdownPendingRemaining => _shutdownPending ? _shutdownPendingAt - DateTime.Now : TimeSpan.Zero;
'''
new = '''    /// <summary>距离实际关机还剩多久。</summary>
    public TimeSpan ShutdownPendingRemaining => _shutdownPending ? _shutdownPendingAt - DateTime.Now : TimeSpan.Zero;

    /// <summary>距离下次久坐提醒还剩多久。</summary>
    public TimeSpan SedentaryReminderRemaining =>
        _settings.SedentaryReminderEnabled && _nextSedentaryUtc != default
            ? _nextSedentaryUtc - DateTime.UtcNow
            : TimeSpan.Zero;

    /// <summary>距离下次喝水提醒还剩多久。</summary>
    public TimeSpan WaterReminderRemaining =>
        _settings.WaterReminderEnabled && _nextWaterUtc != default
            ? _nextWaterUtc - DateTime.UtcNow
            : TimeSpan.Zero;
'''
assert old in s, 'host reminder props'
s = s.replace(old, new, 1)

old = '''        _countdownTimer.Tick += (_, _) =>
        {
            UpdateCountdown();
            UpdateAutoShutdown();
        };
'''
new = '''        _countdownTimer.Tick += (_, _) =>
        {
            UpdateCountdown();
            UpdateAutoShutdown();
            UpdateReminders();
        };
'''
assert old in s, 'host timer tick'
s = s.replace(old, new, 1)

old = '''        _lastShutdownCheck = DateTime.Now;
        _countdownTimer.Start();
        UpdateCountdown();
        UpdateAutoShutdown();
        _watchTimer.Start();'''
new = '''        _lastShutdownCheck = DateTime.Now;
        ResetReminderTimers();
        _countdownTimer.Start();
        UpdateCountdown();
        UpdateAutoShutdown();
        UpdateReminders();
        _watchTimer.Start();'''
assert old in s, 'host start reminders'
s = s.replace(old, new, 1)

old = '''    /// <summary>设置变化后重新检查定时关机(不会重复触发已经过的时间点)。</summary>
    public void RefreshAutoShutdown() => UpdateAutoShutdown();
'''
new = '''    /// <summary>设置变化后重新检查定时关机(不会重复触发已经过的时间点)。</summary>
    public void RefreshAutoShutdown() => UpdateAutoShutdown();

    /// <summary>重新开始久坐/喝水提醒的计时(设置变化时调用)。</summary>
    public void RefreshReminders() => ResetReminderTimers();

    private void ResetReminderTimers()
    {
        DateTime now = DateTime.UtcNow;
        _nextSedentaryUtc = _settings.SedentaryReminderEnabled
            ? now.AddMinutes(Math.Clamp(_settings.SedentaryIntervalMinutes, 5, 240))
            : default;
        _nextWaterUtc = _settings.WaterReminderEnabled
            ? now.AddMinutes(Math.Clamp(_settings.WaterIntervalMinutes, 5, 240))
            : default;
    }

    private void UpdateReminders()
    {
        if (_disposed) return;

        DateTime now = DateTime.UtcNow;
        bool sedentaryDue = false;
        bool waterDue = false;

        if (_settings.SedentaryReminderEnabled)
        {
            int minutes = Math.Clamp(_settings.SedentaryIntervalMinutes, 5, 240);
            if (_nextSedentaryUtc == default)
            {
                _nextSedentaryUtc = now.AddMinutes(minutes);
            }
            else if (now >= _nextSedentaryUtc)
            {
                _nextSedentaryUtc = now.AddMinutes(minutes);
                sedentaryDue = true;
            }
        }
        else
        {
            _nextSedentaryUtc = default;
        }

        if (_settings.WaterReminderEnabled)
        {
            int minutes = Math.Clamp(_settings.WaterIntervalMinutes, 5, 240);
            if (_nextWaterUtc == default)
            {
                _nextWaterUtc = now.AddMinutes(minutes);
            }
            else if (now >= _nextWaterUtc)
            {
                _nextWaterUtc = now.AddMinutes(minutes);
                waterDue = true;
            }
        }
        else
        {
            _nextWaterUtc = default;
        }

        if (!sedentaryDue && !waterDue) return;

        if (sedentaryDue && waterDue)
        {
            if (_visible) ShowParticleText("起来活动 · 喝口水");
            _tray.ShowBalloon("健康提醒", "该起来活动一下,也别忘了喝口水。");
            return;
        }

        if (sedentaryDue)
        {
            if (_visible) ShowParticleText("起来活动一下");
            _tray.ShowBalloon("久坐提醒", $"已经坐了 {_settings.SedentaryIntervalMinutes} 分钟,起来活动一下、伸个懒腰吧。");
        }

        if (waterDue)
        {
            if (_visible) ShowParticleText("该喝水啦");
            _tray.ShowBalloon("喝水提醒", "该喝水啦,补充一点水分吧。");
        }
    }
'''
assert old in s, 'host reminder methods'
s = s.replace(old, new, 1)

io.open(p, 'w', encoding='utf-8', newline='').write(s)

# ---------------- XAML ----------------
p = 'src/DesktopFX/Windows/SettingsWindow.xaml'
s = io.open(p, encoding='utf-8').read()

old = '''                                <TextBlock x:Name="FocusStatus" Text="未开始"
                                           Style="{StaticResource Hint}" Margin="0,8,0,0"/>
                            </StackPanel>
                        </Border>

                        <Border Style="{StaticResource Card}">
                            <StackPanel>
                                <Grid>
                                    <StackPanel>
                                        <TextBlock Text="桌面倒计时 / 纪念日" FontSize="15" FontWeight="SemiBold"/>'''
new = '''                                <TextBlock x:Name="FocusStatus" Text="未开始"
                                           Style="{StaticResource Hint}" Margin="0,8,0,0"/>
                            </StackPanel>
                        </Border>

                        <Border Style="{StaticResource Card}">
                            <StackPanel>
                                <TextBlock Text="健康提醒" Style="{StaticResource SectionTitle}"/>

                                <Grid>
                                    <StackPanel>
                                        <TextBlock Text="久坐提醒" FontSize="15" FontWeight="SemiBold"/>
                                        <TextBlock Text="到时间在桌面用粒子文字提示起来活动,并发送托盘通知"
                                                   Style="{StaticResource Hint}" Margin="0,2,0,0" TextWrapping="Wrap"/>
                                    </StackPanel>
                                    <CheckBox x:Name="SedentaryToggle" HorizontalAlignment="Right" VerticalAlignment="Center"
                                              Style="{StaticResource Switch}"
                                              Checked="SedentaryToggle_Changed" Unchecked="SedentaryToggle_Changed"/>
                                </Grid>
                                <Grid Margin="0,8,0,0">
                                    <Grid.ColumnDefinitions>
                                        <ColumnDefinition Width="88"/>
                                        <ColumnDefinition Width="*"/>
                                    </Grid.ColumnDefinitions>
                                    <TextBlock Text="提醒间隔" VerticalAlignment="Center"/>
                                    <ComboBox x:Name="SedentaryIntervalCombo" Grid.Column="1" MinWidth="130" MaxWidth="180"
                                              HorizontalAlignment="Left"
                                              Style="{StaticResource ComboChip}"
                                              ItemContainerStyle="{StaticResource ComboItem}"
                                              SelectionChanged="ReminderIntervalCombo_SelectionChanged"/>
                                </Grid>
                                <TextBlock x:Name="SedentaryStatus" Style="{StaticResource Hint}"
                                           Margin="0,6,0,0" Text="未启用"/>

                                <Border Height="1" Background="{DynamicResource LineBrush}" Margin="0,12"/>

                                <Grid>
                                    <StackPanel>
                                        <TextBlock Text="喝水提醒" FontSize="15" FontWeight="SemiBold"/>
                                        <TextBlock Text="到时间提醒喝水,桌面粒子文字 + 托盘通知"
                                                   Style="{StaticResource Hint}" Margin="0,2,0,0" TextWrapping="Wrap"/>
                                    </StackPanel>
                                    <CheckBox x:Name="WaterToggle" HorizontalAlignment="Right" VerticalAlignment="Center"
                                              Style="{StaticResource Switch}"
                                              Checked="WaterToggle_Changed" Unchecked="WaterToggle_Changed"/>
                                </Grid>
                                <Grid Margin="0,8,0,0">
                                    <Grid.ColumnDefinitions>
                                        <ColumnDefinition Width="88"/>
                                        <ColumnDefinition Width="*"/>
                                    </Grid.ColumnDefinitions>
                                    <TextBlock Text="提醒间隔" VerticalAlignment="Center"/>
                                    <ComboBox x:Name="WaterIntervalCombo" Grid.Column="1" MinWidth="130" MaxWidth="180"
                                              HorizontalAlignment="Left"
                                              Style="{StaticResource ComboChip}"
                                              ItemContainerStyle="{StaticResource ComboItem}"
                                              SelectionChanged="ReminderIntervalCombo_SelectionChanged"/>
                                </Grid>
                                <TextBlock x:Name="WaterStatus" Style="{StaticResource Hint}"
                                           Margin="0,6,0,0" Text="未启用"/>
                            </StackPanel>
                        </Border>

                        <Border Style="{StaticResource Card}">
                            <StackPanel>
                                <Grid>
                                    <StackPanel>
                                        <TextBlock Text="桌面倒计时 / 纪念日" FontSize="15" FontWeight="SemiBold"/>'''
assert old in s, 'xaml reminder card'
s = s.replace(old, new, 1)
io.open(p, 'w', encoding='utf-8', newline='').write(s)

# ---------------- code-behind ----------------
p = 'src/DesktopFX/Windows/SettingsWindow.xaml.cs'
s = io.open(p, encoding='utf-8').read()

old = '''    private sealed record PositionOption(string Name, TypingParticlePosition Position)
    {
        public override string ToString() => Name;
    }
'''
new = '''    private sealed record PositionOption(string Name, TypingParticlePosition Position)
    {
        public override string ToString() => Name;
    }

    private sealed record IntervalOption(string Name, int Minutes)
    {
        public override string ToString() => Name;
    }
'''
assert old in s, 'interval record'
s = s.replace(old, new, 1)

old = '''    private readonly List<PositionOption> _typingPositionOptions = new();
'''
new = '''    private readonly List<PositionOption> _typingPositionOptions = new();
    private readonly List<IntervalOption> _reminderIntervalOptions = new();
'''
assert old in s, 'interval field'
s = s.replace(old, new, 1)

old = '''        InitShutdownTimeCombos();
        InitTypingPositionCombo();'''
new = '''        InitShutdownTimeCombos();
        InitTypingPositionCombo();
        InitReminderCombos();'''
assert old in s, 'ctor reminder combos'
s = s.replace(old, new, 1)

old = '''            UpdateFocusStatus();
            UpdateShutdownStatus();
        };'''
new = '''            UpdateFocusStatus();
            UpdateShutdownStatus();
            UpdateReminderStatuses();
        };'''
assert old in s, 'perf timer reminders'
s = s.replace(old, new, 1)

old = '''    private void InitShutdownTimeCombos()
    {'''
new = '''    private void InitReminderCombos()
    {
        _reminderIntervalOptions.Clear();
        _reminderIntervalOptions.Add(new IntervalOption("15 分钟", 15));
        _reminderIntervalOptions.Add(new IntervalOption("30 分钟", 30));
        _reminderIntervalOptions.Add(new IntervalOption("45 分钟", 45));
        _reminderIntervalOptions.Add(new IntervalOption("60 分钟", 60));
        _reminderIntervalOptions.Add(new IntervalOption("90 分钟", 90));
        _reminderIntervalOptions.Add(new IntervalOption("120 分钟", 120));
        SedentaryIntervalCombo.ItemsSource = _reminderIntervalOptions;
        WaterIntervalCombo.ItemsSource = _reminderIntervalOptions;
    }

    private void LoadReminderUi()
    {
        SedentaryToggle.IsChecked = _settings.SedentaryReminderEnabled;
        WaterToggle.IsChecked = _settings.WaterReminderEnabled;
        SedentaryIntervalCombo.SelectedItem =
            _reminderIntervalOptions.FirstOrDefault(o => o.Minutes == _settings.SedentaryIntervalMinutes)
            ?? _reminderIntervalOptions[2];
        WaterIntervalCombo.SelectedItem =
            _reminderIntervalOptions.FirstOrDefault(o => o.Minutes == _settings.WaterIntervalMinutes)
            ?? _reminderIntervalOptions[3];
        UpdateReminderStatuses();
    }

    private void UpdateReminderStatuses()
    {
        if (!_settings.SedentaryReminderEnabled)
        {
            SedentaryStatus.Text = "未启用";
        }
        else
        {
            TimeSpan remain = _host.SedentaryReminderRemaining;
            if (remain < TimeSpan.Zero) remain = TimeSpan.Zero;
            int totalSeconds = (int)remain.TotalSeconds;
            SedentaryStatus.Text =
                $"每 {_settings.SedentaryIntervalMinutes} 分钟提醒一次 · 下次在 {totalSeconds / 60:00}:{totalSeconds % 60:00} 后";
        }

        if (!_settings.WaterReminderEnabled)
        {
            WaterStatus.Text = "未启用";
        }
        else
        {
            TimeSpan remain = _host.WaterReminderRemaining;
            if (remain < TimeSpan.Zero) remain = TimeSpan.Zero;
            int totalSeconds = (int)remain.TotalSeconds;
            WaterStatus.Text =
                $"每 {_settings.WaterIntervalMinutes} 分钟提醒一次 · 下次在 {totalSeconds / 60:00}:{totalSeconds % 60:00} 后";
        }
    }

    private void SedentaryToggle_Changed(object sender, RoutedEventArgs e)
    {
        if (_loading) return;
        _settings.SedentaryReminderEnabled = SedentaryToggle.IsChecked == true;
        _host.RefreshReminders();
        UpdateReminderStatuses();
        _host.SaveNow();
    }

    private void WaterToggle_Changed(object sender, RoutedEventArgs e)
    {
        if (_loading) return;
        _settings.WaterReminderEnabled = WaterToggle.IsChecked == true;
        _host.RefreshReminders();
        UpdateReminderStatuses();
        _host.SaveNow();
    }

    private void ReminderIntervalCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_loading) return;
        if (SedentaryIntervalCombo.SelectedItem is IntervalOption sedentary)
        {
            _settings.SedentaryIntervalMinutes = sedentary.Minutes;
        }
        if (WaterIntervalCombo.SelectedItem is IntervalOption water)
        {
            _settings.WaterIntervalMinutes = water.Minutes;
        }
        _host.RefreshReminders();
        UpdateReminderStatuses();
        _host.SaveNow();
    }

    private void InitShutdownTimeCombos()
    {'''
assert old in s, 'reminder helpers'
s = s.replace(old, new, 1)

old = '''        LoadCountdownUi();
        LoadShutdownUi();

        Fps30.IsChecked = _settings.Fps == 30;'''
new = '''        LoadCountdownUi();
        LoadShutdownUi();
        LoadReminderUi();

        Fps30.IsChecked = _settings.Fps == 30;'''
assert old in s, 'loadvalues reminders'
s = s.replace(old, new, 1)

old = '''        LoadCountdownUi();
        LoadShutdownUi();

        ApplyUiTheme();'''
new = '''        LoadCountdownUi();
        LoadShutdownUi();
        LoadReminderUi();

        ApplyUiTheme();'''
assert old in s, 'refresh reminders'
s = s.replace(old, new, 1)

io.open(p, 'w', encoding='utf-8', newline='').write(s)
print('reminders patch ok')
