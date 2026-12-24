using System;
using System.Collections.Generic;
using System.Globalization;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Glimmer.Models;

namespace Glimmer.Windows;

/// <summary>
/// 原创 Q 版矢量小动物绘制:圆润大头、小身体、大眼高光、腮红与弹跳敲键盘节奏。
/// 白猫 / 小兔 / 小柴犬 / 小狐狸 / 小熊猫 / 小企鹅 / 小恐龙 / 小仓鼠。
/// </summary>
internal sealed class CatPetView : FrameworkElement
{
    private static readonly Brush PupilBrush = MakeBrush("#FF2B211C");
    private static readonly Brush WhiteBrush = MakeBrush("#FFFFFFFF");
    private static readonly Brush BlushBrush = MakeBrush("#73FF9FB0");
    private static readonly Brush KeyboardBrush = MakeBrush("#FF343B4A");
    private static readonly Brush KeyBrush = MakeBrush("#FF545E73");
    private static readonly Pen KeyOutlinePen = MakePen("#FF20242E", 1.5);
    private static readonly Brush ShadowBrush = MakeBrush("#2E000000");
    private static readonly Brush BubbleBrush = MakeBrush("#F0262B36");
    private static readonly Brush BubbleBorderBrush = MakeBrush("#CCFFFFFF");
    private static readonly Brush ZBrush = MakeBrush("#FFE8ECF5");
    private static readonly Typeface UiTypeface = new(new FontFamily("Microsoft YaHei UI, Segoe UI"), FontStyles.Normal, FontWeights.SemiBold, FontStretches.Normal);
    private static readonly Brush KeycapBase = MakeBrush("#E619193D");
    private static readonly Pen KeycapRim = MakePen("#FFC2D0FF", 0.8);
    private static readonly Pen KeycapHighlight = MakePen("#80FFFFFF", 0.8);

    // 白猫
    private static readonly Brush CatFur = MakeBrush("#FFFFFBF5");
    private static readonly Brush CatCream = MakeBrush("#FFFFFFFF");
    private static readonly Brush CatPink = MakeBrush("#FFF7BECB");
    private static readonly Brush CatIris = MakeBrush("#FF79BEEB");
    private static readonly Brush CatIrisDark = MakeBrush("#FF4E7FA6");
    private static readonly Pen CatOutline = MakePen("#FFA8968A", 2.3);
    private static readonly Pen CatStripe = MakePen("#FFE3D6C8", 2.2);
    private static readonly Pen CatTailOuter = MakePen("#FFA8968A", 11);
    private static readonly Pen CatTailInner = MakePen("#FFFFFBF5", 6.5);
    private static readonly Pen CatArm = MakePen("#FFFFFBF5", 7.5);
    private static readonly Pen CatArmOutline = MakePen("#FFA8968A", 10.5);
    private static readonly Pen CatWhisker = MakePen("#99A8968A", 1.3);
    private static readonly Pen CatMouth = MakePen("#FFA8968A", 1.7);
    private static readonly Pen CatEyeLine = MakePen("#FFA8968A", 1.5);

    // 小兔
    private static readonly Brush RbFur = MakeBrush("#FFFFFDF9");
    private static readonly Brush RbCream = MakeBrush("#FFFFFFFF");
    private static readonly Brush RbPink = MakeBrush("#FFF8BCCB");
    private static readonly Brush RbEye = MakeBrush("#FF5A4034");
    private static readonly Pen RbOutline = MakePen("#FFB09A8C", 2.3);
    private static readonly Pen RbArm = MakePen("#FFFFFDF9", 7.5);
    private static readonly Pen RbArmOutline = MakePen("#FFB09A8C", 10.5);
    private static readonly Pen RbMouth = MakePen("#FFB09A8C", 1.7);
    private static readonly Pen RbEyeLine = MakePen("#FF5A4034", 1.4);

    // 小柴犬
    private static readonly Brush ShFur = MakeBrush("#FFF7B267");
    private static readonly Brush ShCream = MakeBrush("#FFFFF6E8");
    private static readonly Brush ShEye = MakeBrush("#FF3E2C22");
    private static readonly Brush ShNose = MakeBrush("#FF3A2A20");
    private static readonly Brush ShTongue = MakeBrush("#FFF59AA8");
    private static readonly Pen ShOutline = MakePen("#FF9A6234", 2.3);
    private static readonly Pen ShTailOuter = MakePen("#FF9A6234", 11);
    private static readonly Pen ShTailInner = MakePen("#FFF7B267", 6.5);
    private static readonly Pen ShArm = MakePen("#FFF7B267", 7.5);
    private static readonly Pen ShArmOutline = MakePen("#FF9A6234", 10.5);
    private static readonly Pen ShMouth = MakePen("#FF9A6234", 1.7);
    private static readonly Pen ShEyeLine = MakePen("#FF3E2C22", 1.4);

    // 小狐狸
    private static readonly Brush FoFur = MakeBrush("#FFF58A54");
    private static readonly Brush FoCream = MakeBrush("#FFFFF7EC");
    private static readonly Brush FoEye = MakeBrush("#FF3E2C22");
    private static readonly Brush FoNose = MakeBrush("#FF3A2A20");
    private static readonly Pen FoOutline = MakePen("#FF9A4E2E", 2.3);
    private static readonly Pen FoArm = MakePen("#FFF58A54", 7.5);
    private static readonly Pen FoArmOutline = MakePen("#FF9A4E2E", 10.5);
    private static readonly Pen FoMouth = MakePen("#FF9A4E2E", 1.7);
    private static readonly Pen FoEyeLine = MakePen("#FF3E2C22", 1.4);

    // 小熊猫
    private static readonly Brush RpFur = MakeBrush("#FFD9774A");
    private static readonly Brush RpDark = MakeBrush("#FF5A3A30");
    private static readonly Brush RpCream = MakeBrush("#FFFFF7EE");
    private static readonly Brush RpEye = MakeBrush("#FF3A2822");
    private static readonly Pen RpOutline = MakePen("#FF7A4330", 2.3);
    private static readonly Pen RpTailOuter = MakePen("#FF7A4330", 13);
    private static readonly Pen RpTailInner = MakePen("#FFD9774A", 9.5);
    private static readonly Pen RpTailRing = MakePen("#FFFFF7EE", 6.5);
    private static readonly Pen RpArm = MakePen("#FFD9774A", 7.5);
    private static readonly Pen RpArmOutline = MakePen("#FF7A4330", 10.5);
    private static readonly Pen RpMouth = MakePen("#FF7A4330", 1.7);
    private static readonly Pen RpEyeLine = MakePen("#FF3A2822", 1.4);

    // 小企鹅
    private static readonly Brush PgDark = MakeBrush("#FF3E4C66");
    private static readonly Brush PgWhite = MakeBrush("#FFFDFDFB");
    private static readonly Brush PgOrange = MakeBrush("#FFFFB35C");
    private static readonly Brush PgCheek = MakeBrush("#B3FF9FB0");
    private static readonly Brush PgEye = MakeBrush("#FF273247");
    private static readonly Pen PgOutline = MakePen("#FF273247", 2.3);
    private static readonly Pen PgArm = MakePen("#FF3E4C66", 7.5);
    private static readonly Pen PgArmOutline = MakePen("#FF273247", 10.5);
    private static readonly Pen PgEyeLine = MakePen("#FF273247", 1.6);

    // 小恐龙
    private static readonly Brush DiFur = MakeBrush("#FF8FE0B4");
    private static readonly Brush DiCream = MakeBrush("#FFF8F8DC");
    private static readonly Brush DiSpike = MakeBrush("#FFFFCB6B");
    private static readonly Brush DiEye = MakeBrush("#FF2F4A3E");
    private static readonly Pen DiOutline = MakePen("#FF4E9474", 2.3);
    private static readonly Pen DiArm = MakePen("#FF8FE0B4", 7.5);
    private static readonly Pen DiArmOutline = MakePen("#FF4E9474", 10.5);
    private static readonly Pen DiMouth = MakePen("#FF4E9474", 1.8);
    private static readonly Pen DiEyeLine = MakePen("#FF2F4A3E", 1.4);

    // 小仓鼠
    private static readonly Brush HmFur = MakeBrush("#FFF9D08C");
    private static readonly Brush HmCream = MakeBrush("#FFFFF8EC");
    private static readonly Brush HmPink = MakeBrush("#FFF9BCC8");
    private static readonly Brush HmEye = MakeBrush("#FF4A3528");
    private static readonly Pen HmOutline = MakePen("#FFA6733E", 2.3);
    private static readonly Pen HmArm = MakePen("#FFF9D08C", 7.5);
    private static readonly Pen HmArmOutline = MakePen("#FFA6733E", 10.5);
    private static readonly Pen HmMouth = MakePen("#FFA6733E", 1.7);
    private static readonly Pen HmEyeLine = MakePen("#FF4A3528", 1.4);

    private double _time;
    private double _hover = 1.0;
    private double _pawLeft;
    private double _pawRight;
    private bool _nextLeft = true;
    private string _keyLabel = string.Empty;
    private const double KeyLabelHold = 0.22;
    private const double KeyLabelDuration = 1.2;
    private double _keyAge = 99;
    private double _lookX;
    private double _lookY;
    private double _reach;
    private double _reachDir = 1;
    private double _blinkClock = 1.2;
    private double _bounce;
    private CatPetSkin _skin = CatPetSkin.WhiteCat;

    // 互动状态:摸头、喂食、气泡、拖拽
    private const double PetDuration = 1.8;
    private const double FeedDuration = 2.6;
    private const double SpeechDuration = 2.4;
    private double _petAge;
    private double _feedAge;
    private double _speechAge = 99;
    private string _speechText = string.Empty;
    private bool _dragging;

    // 空闲小动作、漫步、情绪与节日
    private PetAction _action = PetAction.None;
    private double _actionAge;
    private double _actionDuration;
    private bool _walking;
    private int _facing = 1;
    private CatPetMood _mood = CatPetMood.Calm;
    private CatPetFestival _festival = CatPetFestival.None;
    private int _propVariant;
    private double _nextPropRotate = 3600;
    private readonly Random _propRng = new();
    private bool _showTypingAnimation = true;
    private bool _showMood = true;
    private bool _showProps = true;
    private bool _showFestivalWeather = true;

    // 时段状态与天气联动
    private const double YawnDuration = 2.2;
    private const double DozeDuration = 4.5;
    private double _yawnAge;
    private double _dozeAge;
    private CatPetWeather _weather = CatPetWeather.None;
    private PetTimePeriod _period = PetTimePeriod.Day;

    private static readonly Brush HeartBrush = MakeBrush("#FFFF7BA6");
    private static readonly Brush HeartLightBrush = MakeBrush("#FFFFB3CC");
    private static readonly Brush FishBrush = MakeBrush("#FFFFA45B");
    private static readonly Brush FishBellyBrush = MakeBrush("#FFFFE0B8");
    private static readonly Brush FishFinBrush = MakeBrush("#FFF07F3A");
    private static readonly double[] HeartOffsets = { -0.24, -0.10, 0.08, 0.22, -0.02 };

    // Bongo Cat 经典键盘模式(MIT 授权 PNG 帧)动画状态
    private static readonly Dictionary<string, BitmapImage> BongoBitmaps = new();
    private double _bongoLeftAge = 99;
    private double _bongoRightAge = 99;
    private double _bongoKeyAge = 99;
    private double _bongoFaceAge = 99;
    private int _bongoLeftFrame = -1;
    private int _bongoRightFrame = -1;
    private int _bongoKeyFrame = -1;
    private int _bongoFaceFrame = -1;
    private bool _bongoGenericLeft;

    public CatPetView()
    {
        RenderOptions.SetBitmapScalingMode(this, BitmapScalingMode.HighQuality);
    }

    public bool ShowKeyNames { get; set; } = true;

    /// <summary>敲键盘时的左右倾斜、按键光斑与敲击弧线。</summary>
    public bool ShowTypingAnimation
    {
        get => _showTypingAnimation;
        set
        {
            if (_showTypingAnimation == value) return;
            _showTypingAnimation = value;
            if (!value)
            {
                _pawLeft = 0;
                _pawRight = 0;
                _bongoLeftAge = 99;
                _bongoRightAge = 99;
                _bongoKeyAge = 99;
            }
            InvalidateVisual();
        }
    }

    /// <summary>是否显示情绪徽标。</summary>
    public bool ShowMood
    {
        get => _showMood;
        set
        {
            if (_showMood == value) return;
            _showMood = value;
            InvalidateVisual();
        }
    }

    /// <summary>是否显示时段摆件(咖啡/水/灯笼)。</summary>
    public bool ShowProps
    {
        get => _showProps;
        set
        {
            if (_showProps == value) return;
            _showProps = value;
            if (_showProps) PickPropVariant();
            else InvalidateVisual();
        }
    }

    /// <summary>是否显示节日换装与天气联动装饰。</summary>
    public bool ShowFestivalWeather
    {
        get => _showFestivalWeather;
        set
        {
            if (_showFestivalWeather == value) return;
            _showFestivalWeather = value;
            InvalidateVisual();
        }
    }

    public CatPetSkin Skin
    {
        get => _skin;
        set
        {
            if (_skin == value) return;
            _skin = value;
            InvalidateVisual();
        }
    }

    private bool _paused;

    public bool Paused
    {
        get => _paused;
        set
        {
            if (_paused == value) return;
            _paused = value;
            if (_paused)
            {
                _pawLeft = 0;
                _pawRight = 0;
                _reach = 0;
                _bounce = 0;
                _keyAge = 99;
                _bongoLeftAge = 99;
                _bongoRightAge = 99;
                _bongoKeyAge = 99;
                _bongoFaceAge = 99;
                _action = PetAction.None;
                _walking = false;
            }
            InvalidateVisual();
        }
    }

    public double HoverTarget { get; set; } = 1.0;

    public bool IsAnimating =>
        CompanionIdlePhase is > 0 and < 1.0 ||
        _pawLeft > 0.01 || _pawRight > 0.01 || _keyAge < KeyLabelDuration || _reach > 0.01 ||
        _bounce > 0.01 || Math.Abs(_hover - HoverTarget) > 0.01 ||
        _bongoLeftAge < 1.0 || _bongoRightAge < 1.0 || _bongoKeyAge < 1.0 || _bongoFaceAge < 3.0 ||
        _petAge > 0 || _feedAge > 0 || _speechAge < SpeechDuration || _dragging ||
        _yawnAge > 0 || _dozeAge > 0 || _action != PetAction.None || _walking;

    /// <summary>当前空闲小动作。</summary>
    public PetAction Action => _action;

    /// <summary>漫步中:步伐起伏、左右轻摆。</summary>
    public bool Walking
    {
        get => _walking;
        set
        {
            if (_walking == value) return;
            _walking = value;
            InvalidateVisual();
        }
    }

    /// <summary>朝向:1 朝右,-1 朝左。</summary>
    public int Facing
    {
        get => _facing;
        set
        {
            int v = value < 0 ? -1 : 1;
            if (_facing == v) return;
            _facing = v;
            InvalidateVisual();
        }
    }

    /// <summary>情绪状态,用于头顶小徽标与动作倾向。</summary>
    public CatPetMood Mood
    {
        get => _mood;
        set
        {
            if (_mood == value) return;
            _mood = value;
            InvalidateVisual();
        }
    }

    /// <summary>节日换装。</summary>
    public CatPetFestival Festival
    {
        get => _festival;
        set
        {
            if (_festival == value) return;
            _festival = value;
            InvalidateVisual();
        }
    }

    /// <summary>播放一个空闲小动作。</summary>
    public void PlayAction(PetAction action)
    {
        if (action == PetAction.None) return;
        _yawnAge = 0;
        _dozeAge = 0;
        _action = action;
        _actionAge = 0;
        _actionDuration = action switch
        {
            PetAction.Stretch => 1.9,
            PetAction.Groom => 1.6,
            PetAction.EarFlick => 0.9,
            PetAction.TailChase => 1.7,
            PetAction.Roll => 1.5,
            PetAction.Sneeze => 1.3,
            PetAction.Scratch => 1.5,
            PetAction.LookAround => 2.0,
            PetAction.Startle => 0.9,
            _ => 1.0,
        };
        _bounce = Math.Max(_bounce, 0.55);
        InvalidateVisual();
    }

    /// <summary>摸头互动:开心眯眼、弹跳并冒出爱心。</summary>
    public void Pet()
    {
        _yawnAge = 0;
        _dozeAge = 0;
        _petAge = PetDuration;
        _bounce = 1;
        InvalidateVisual();
    }

    /// <summary>喂食互动:小鱼送到嘴边,吃完开心眯眼。</summary>
    public void Feed()
    {
        _yawnAge = 0;
        _dozeAge = 0;
        _feedAge = FeedDuration;
        _bounce = 1;
        InvalidateVisual();
    }

    /// <summary>清晨打哈欠。</summary>
    public void Yawn()
    {
        _yawnAge = YawnDuration;
        _bounce = 1;
        InvalidateVisual();
    }

    /// <summary>午后打盹。</summary>
    public void Doze()
    {
        _dozeAge = DozeDuration;
        InvalidateVisual();
    }

    /// <summary>取消打盹状态,恢复清醒。</summary>
    public void StopDoze()
    {
        if (_dozeAge <= 0) return;
        _dozeAge = 0;
        InvalidateVisual();
    }

    /// <summary>是否处于安静空闲状态,可以触发打哈欠/打盹等小动作。</summary>
    public bool IsIdleCalm =>
        _petAge <= 0 && _feedAge <= 0 && _yawnAge <= 0 && _dozeAge <= 0 &&
        _speechAge >= SpeechDuration && !_dragging && _action == PetAction.None && !_walking &&
        _pawLeft <= 0.01 && _pawRight <= 0.01 && _keyAge >= 1.2 &&
        _bongoLeftAge >= 1.0 && _bongoRightAge >= 1.0;

    /// <summary>天气联动:下雨撑伞、下雪围围巾。</summary>
    public CatPetWeather Weather
    {
        get => _weather;
        set
        {
            if (_weather == value) return;
            _weather = value;
            InvalidateVisual();
        }
    }

    /// <summary>当前时段,决定灯笼等时段装饰。</summary>
    public PetTimePeriod Period
    {
        get => _period;
        set
        {
            if (_period == value) return;
            _period = value;
            if (_showProps) PickPropVariant();
            else InvalidateVisual();
        }
    }

    /// <summary>随机切换当前时段摆件的样式,并安排下次自动更换。</summary>
    private void PickPropVariant()
    {
        int next = _propRng.Next(8);
        if (next == _propVariant) next = (next + 1 + _propRng.Next(7)) % 8;
        _propVariant = next;
        _nextPropRotate = _time + _propRng.Next(2400, 4800);
        InvalidateVisual();
    }

    /// <summary>弹出对话气泡。</summary>
    public void Say(string text)
    {
        if (string.IsNullOrWhiteSpace(text)) return;
        _speechText = text;
        _speechAge = 0;
        InvalidateVisual();
    }

    /// <summary>拖动中:宠物轻微晃动。</summary>
    public bool Dragging
    {
        get => _dragging;
        set
        {
            if (_dragging == value) return;
            _dragging = value;
            if (_dragging)
            {
                _reach = 0;
                _bounce = 1;
            }
            InvalidateVisual();
        }
    }

    public void PressKey(string? label, int vk = 0)
    {
        if (!string.IsNullOrEmpty(label))
        {
            _keyLabel = label;
            _keyAge = 0;
        }
        if (!_showTypingAnimation)
        {
            InvalidateVisual();
            return;
        }

        if (_skin == CatPetSkin.BongoCat)
        {
            PressBongoKey(vk);
            InvalidateVisual();
            return;
        }

        if (_nextLeft)
        {
            _pawLeft = 1;
            _nextLeft = false;
        }
        else
        {
            _pawRight = 1;
            _nextLeft = true;
        }

        _bounce = 1;
        InvalidateVisual();
    }

    private void PressBongoKey(int vk)
    {
        int keyFrame = vk switch
        {
            0x11 or 0xA2 or 0xA3 => 0, // Ctrl
            0x10 or 0xA0 or 0xA1 => 1, // Shift
            0x20 => 2,                 // Space
            0x27 => 3,                 // →
            0x25 => 4,                 // ←
            0x28 => 5,                 // ↓
            0x26 => 6,                 // ↑
            _ => -1,
        };
        if (keyFrame >= 0)
        {
            _bongoKeyFrame = keyFrame;
            _bongoKeyAge = 0;
        }

        bool mappedHand = false;
        switch (vk)
        {
            case 0x57: // W
                _bongoLeftFrame = 0;
                _bongoLeftAge = 0;
                mappedHand = true;
                break;
            case 0x41: // A
                _bongoLeftFrame = 1;
                _bongoLeftAge = 0;
                mappedHand = true;
                break;
            case 0x53: // S
                _bongoLeftFrame = 2;
                _bongoLeftAge = 0;
                mappedHand = true;
                break;
            case 0x44: // D
                _bongoLeftFrame = 1;
                _bongoLeftAge = 0;
                mappedHand = true;
                break;
            case 0x28: // ↓
                _bongoRightFrame = 0;
                _bongoRightAge = 0;
                mappedHand = true;
                break;
            case 0x25: // ←
                _bongoRightFrame = 1;
                _bongoRightAge = 0;
                mappedHand = true;
                break;
            case 0x26: // ↑
                _bongoRightFrame = 2;
                _bongoRightAge = 0;
                mappedHand = true;
                break;
            case 0x27: // →
                _bongoRightFrame = 3;
                _bongoRightAge = 0;
                mappedHand = true;
                break;
        }

        if (vk is >= 0x61 and <= 0x64)
        {
            _bongoFaceFrame = vk - 0x61;
            _bongoFaceAge = 0;
        }

        if (!mappedHand && keyFrame < 0 && vk is not (>= 0x61 and <= 0x64))
        {
            if (_bongoGenericLeft)
            {
                _bongoLeftFrame = 0;
                _bongoLeftAge = 0;
            }
            else
            {
                _bongoRightFrame = 0;
                _bongoRightAge = 0;
            }
            _bongoGenericLeft = !_bongoGenericLeft;
        }
    }

    public void NudgeReach(int direction, double amount)
    {
        if (_skin == CatPetSkin.BongoCat) return;
        _reachDir = direction >= 0 ? 1 : -1;
        _reach = Math.Max(_reach, Math.Clamp(amount, 0.4, 1.0));
    }

    public void Tick(double dt, double lookX, double lookY, bool active)
    {
        bool changed = false;
        double targetHover = _petAge > 0 || _feedAge > 0 || _dragging ? 1.0 : HoverTarget;
        double hoverStep = Math.Min(1.0, dt * 10.0);
        if (Math.Abs(_hover - targetHover) > 0.001)
        {
            _hover += (targetHover - _hover) * hoverStep;
            changed = true;
        }

        if (!_paused)
        {
            _time += dt;
            _blinkClock += dt;
            double targetLookX = active ? lookX : 0;
            double targetLookY = active ? lookY : 0;
            if (_action == PetAction.LookAround)
            {
                double t = _actionAge / Math.Max(0.01, _actionDuration);
                targetLookX = Math.Sin(t * Math.PI * 2.0) * 0.9;
                targetLookY = Math.Sin(t * Math.PI * 4.0) * 0.25;
            }
            double smooth = Math.Min(1.0, dt * 6.5);
            _lookX += (targetLookX - _lookX) * smooth;
            _lookY += (targetLookY - _lookY) * smooth;
            if (IsCompanionSkin(_skin)) changed = true;

            if (_pawLeft > 0)
            {
                _pawLeft = Math.Max(0, _pawLeft - dt * 7.2);
                changed = true;
            }
            if (_pawRight > 0)
            {
                _pawRight = Math.Max(0, _pawRight - dt * 7.2);
                changed = true;
            }
            if (_reach > 0)
            {
                _reach = Math.Max(0, _reach - dt * 1.9);
                changed = true;
            }
            if (_bounce > 0)
            {
                _bounce = Math.Max(0, _bounce - dt * 5.2);
                changed = true;
            }
            if (_feedAge > 0)
            {
                _bounce = Math.Max(_bounce, 0.35 + 0.28 * Math.Sin(_time * 15.0));
            }
            if (_keyAge < 1.35)
            {
                _keyAge += dt;
                changed = true;
            }
            if (_bongoLeftAge < 1.0)
            {
                _bongoLeftAge += dt;
                changed = true;
            }
            if (_bongoRightAge < 1.0)
            {
                _bongoRightAge += dt;
                changed = true;
            }
            if (_bongoKeyAge < 1.0)
            {
                _bongoKeyAge += dt;
                changed = true;
            }
            if (_bongoFaceAge < 3.0)
            {
                _bongoFaceAge += dt;
                changed = true;
            }
            if (_action != PetAction.None)
            {
                _actionAge += dt;
                if (_actionAge >= _actionDuration)
                {
                    _action = PetAction.None;
                    _actionAge = 0;
                }
                changed = true;
            }
            if (_showProps && _time >= _nextPropRotate)
            {
                PickPropVariant();
            }

            changed = true;
        }

        if (_petAge > 0)
        {
            _petAge = Math.Max(0, _petAge - dt);
            changed = true;
        }
        if (_feedAge > 0)
        {
            _feedAge = Math.Max(0, _feedAge - dt);
            changed = true;
        }
        if (_speechAge < SpeechDuration)
        {
            _speechAge += dt;
            changed = true;
        }
        if (_yawnAge > 0)
        {
            _yawnAge = Math.Max(0, _yawnAge - dt);
            changed = true;
        }
        if (_dozeAge > 0)
        {
            _dozeAge = Math.Max(0, _dozeAge - dt);
            changed = true;
        }

        if (changed) InvalidateVisual();
    }

    protected override void OnRender(DrawingContext dc)
    {
        double width = ActualWidth;
        double height = ActualHeight;
        if (width <= 1 || height <= 1) return;

        dc.PushOpacity(Math.Clamp(_hover, 0.25, 1.0));
        if (_dragging)
            dc.PushTransform(new RotateTransform(Math.Sin(_time * 10.0) * 3.2, width * 0.5, height * 0.65));
        if (_facing < 0) dc.PushTransform(new ScaleTransform(-1, 1, width * 0.5, 0));
        double scale = width / 120.0;
        dc.PushTransform(new ScaleTransform(scale, scale));
        DrawPet(dc);
        dc.Pop();
        if (_facing < 0) dc.Pop();
        if (_dragging) dc.Pop();
        DrawPetAccessories(dc, width, height);
        dc.Pop();

        DrawInteractionOverlay(dc, width, height);
    }

    private static bool IsKuroSkin(CatPetSkin skin) =>
        skin is CatPetSkin.KuroBlack or CatPetSkin.KuroOrangeWhite or CatPetSkin.KuroShorthair or CatPetSkin.KuroSiamese;

    private static readonly Dictionary<string, Brush> DynBrushes = new();
    private static readonly Dictionary<string, Pen> DynPens = new();

    private static Brush Br(string hex)
    {
        if (DynBrushes.TryGetValue(hex, out Brush? cached)) return cached;
        Brush brush = MakeBrush(hex);
        DynBrushes[hex] = brush;
        return brush;
    }

    private static Brush GradBr(string topHex, string bottomHex)
    {
        string key = "grad:" + topHex + ":" + bottomHex;
        if (DynBrushes.TryGetValue(key, out Brush? cached)) return cached;
        var brush = new LinearGradientBrush(
            (Color)ColorConverter.ConvertFromString(topHex),
            (Color)ColorConverter.ConvertFromString(bottomHex),
            new Point(0, 0), new Point(0.35, 1));
        brush.Freeze();
        DynBrushes[key] = brush;
        return brush;
    }

    private static Pen Pn(string hex, double thickness)
    {
        string key = hex + ":" + thickness.ToString("0.##", CultureInfo.InvariantCulture);
        if (DynPens.TryGetValue(key, out Pen? cached)) return cached;
        Pen pen = MakePen(hex, thickness);
        DynPens[key] = pen;
        return pen;
    }

    private void DrawKuroCat(DrawingContext dc)
    {
        string body, shade, chest, earOuter, earInner, tail, stripe, eye, nose, mouth, whisker, leg, paw;
        bool headPatch = false, whiteFace = false, mask = false, tailStripes = false, bodyPatch = false, bodyStripes = false;
        switch (_skin)
        {
            case CatPetSkin.KuroOrangeWhite:
                body = "#FFF2EEE4"; shade = "#FFE7DFD1"; chest = "#FFFFFCF7";
                earOuter = "#FFD8AA73"; earInner = "#FFF4C7B6"; tail = "#FFD8AA73"; stripe = "#FFA57543";
                eye = "#FFF2B33D"; nose = "#FFE9A3A8"; mouth = "#FF8D8170"; whisker = "#FF8D8170";
                leg = "#FFF2EEE4"; paw = "#FFF2EEE4";
                headPatch = true; tailStripes = true; bodyPatch = true;
                break;
            case CatPetSkin.KuroShorthair:
                body = "#FFC2C5C1"; shade = "#FFADB1AE"; chest = "#FFF2EEE4";
                earOuter = "#FFC2C5C1"; earInner = "#FFF4C7B6"; tail = "#FFC2C5C1"; stripe = "#FF55595A";
                eye = "#FFE8C33F"; nose = "#FFE9A3A8"; mouth = "#FF8D8170"; whisker = "#FF8D8170";
                leg = "#FFF2EEE4"; paw = "#FFF2EEE4";
                whiteFace = true; tailStripes = true; bodyStripes = true;
                break;
            case CatPetSkin.KuroSiamese:
                body = "#FFF6EFE4"; shade = "#FFE9DAC7"; chest = "#FFFBF7F0";
                earOuter = "#FF35261F"; earInner = "#FF5D463A"; tail = "#FF35261F"; stripe = "#FF35261F";
                eye = "#FF8FD0F0"; nose = "#FF241714"; mouth = "#FF8D7867"; whisker = "#FF7A6353";
                leg = "#FF35261F"; paw = "#FF35261F";
                mask = true;
                break;
            default:
                body = "#FF161618"; shade = "#FF0D0D10"; chest = "#FF1E1E23";
                earOuter = "#FF161618"; earInner = "#FF2A2A31"; tail = "#FF161618"; stripe = "#FF2A2A31";
                eye = "#FFD7F25A"; nose = "#FF2E2E34"; mouth = "#FF9AA0AA"; whisker = "#FFE0E6EB";
                leg = "#FF161618"; paw = "#FF161618";
                break;
        }

        double bob = Math.Sin(_time * 2.0) * 0.7 - _bounce * 1.4;
        var bodyFill = GradBr(body, shade);

        // 尾巴
        double sway = Math.Sin(_time * 1.7) * 3.2;
        var tailGeo = new StreamGeometry();
        using (StreamGeometryContext ctx = tailGeo.Open())
        {
            ctx.BeginFigure(new Point(94, 130), false, false);
            ctx.BezierTo(new Point(116, 133), new Point(133 + sway, 122), new Point(128 + sway, 103), true, false);
            ctx.QuadraticBezierTo(new Point(126 + sway, 95), new Point(120 + sway, 98), true, false);
        }
        tailGeo.Freeze();
        dc.DrawGeometry(null, Pn(tail, 10), tailGeo);
        if (tailStripes)
        {
            Pen sp = Pn(stripe, 3.2);
            dc.DrawLine(sp, new Point(109, 129), new Point(108, 136));
            dc.DrawLine(sp, new Point(120, 123), new Point(124, 128));
            dc.DrawLine(sp, new Point(127 + sway, 113), new Point(133 + sway, 114));
            dc.DrawLine(sp, new Point(128 + sway, 104), new Point(133 + sway, 101));
        }
        else if (mask)
        {
            // 暹罗猫尾巴纯深色，无条纹
        }

        // 身体
        var bodyGeo = new StreamGeometry();
        using (StreamGeometryContext ctx = bodyGeo.Open())
        {
            ctx.BeginFigure(new Point(70, 66), true, true);
            ctx.BezierTo(new Point(50, 68), new Point(39, 94), new Point(38, 122), true, false);
            ctx.BezierTo(new Point(37, 137), new Point(50, 144), new Point(70, 144), true, false);
            ctx.BezierTo(new Point(90, 144), new Point(103, 137), new Point(102, 122), true, false);
            ctx.BezierTo(new Point(101, 94), new Point(90, 68), new Point(70, 66), true, false);
        }
        bodyGeo.Freeze();
        dc.DrawGeometry(bodyFill, null, bodyGeo);

        dc.PushClip(bodyGeo);
        if (bodyPatch)
        {
            dc.DrawEllipse(Br(earOuter), null, new Point(99, 112), 22, 34);
            dc.DrawEllipse(Br(chest), null, new Point(62, 104), 17, 38);
        }
        if (bodyStripes)
        {
            Pen bp = Pn(stripe, 3.4);
            dc.DrawLine(bp, new Point(41, 96), new Point(48, 104));
            dc.DrawLine(bp, new Point(39, 108), new Point(46, 115));
            dc.DrawLine(bp, new Point(99, 96), new Point(92, 104));
            dc.DrawLine(bp, new Point(101, 108), new Point(94, 115));
        }
        dc.Pop();

        // 胸腹浅色
        dc.DrawEllipse(Br(chest), null, new Point(70, 112), 17, 25);
        if (mask)
        {
            var fade = new LinearGradientBrush(
                (Color)ColorConverter.ConvertFromString("#FF35261F"),
                (Color)ColorConverter.ConvertFromString("#0035261F"),
                new Point(0, 0), new Point(0, 1));
            fade.Freeze();
            dc.DrawEllipse(fade, null, new Point(70, 108), 12, 26);
        }

        // 后脚
        dc.DrawEllipse(Br(leg), null, new Point(47, 141), 10, 5);
        dc.DrawEllipse(Br(leg), null, new Point(93, 141), 10, 5);

        // 头部(随鼠标轻微移动/倾斜)
        dc.PushTransform(new TranslateTransform(_lookX * 2.2, _lookY * 1.2 + bob));
        dc.PushTransform(new RotateTransform(_lookX * 4.0, 70, 78));

        // 耳朵
        DrawKuroEar(dc, false, earOuter, earInner, bodyFill);
        DrawKuroEar(dc, true, earOuter, earInner, bodyFill);

        var headGeo = new EllipseGeometry(new Point(70, 54), 27, 24);
        dc.DrawGeometry(bodyFill, null, headGeo);
        dc.PushClip(headGeo);
        if (headPatch)
        {
            dc.DrawEllipse(Br(earOuter), null, new Point(70, 36), 29, 17);
            dc.DrawEllipse(Br(chest), null, new Point(70, 50), 9, 19);
            dc.DrawEllipse(Br(chest), null, new Point(70, 64), 19, 13);
        }
        if (whiteFace)
        {
            dc.DrawEllipse(Br(chest), null, new Point(70, 65), 22, 14);
            Pen hp = Pn(stripe, 2.8);
            dc.DrawLine(hp, new Point(61, 34), new Point(62, 42));
            dc.DrawLine(hp, new Point(70, 32), new Point(70, 41));
            dc.DrawLine(hp, new Point(79, 34), new Point(78, 42));
            dc.DrawLine(hp, new Point(44, 57), new Point(51, 59));
            dc.DrawLine(hp, new Point(96, 57), new Point(89, 59));
        }
        if (mask)
        {
            var maskBrush = new RadialGradientBrush
            {
                Center = new Point(0.5, 0.5),
                GradientOrigin = new Point(0.5, 0.5),
                RadiusX = 0.5,
                RadiusY = 0.5,
            };
            maskBrush.GradientStops.Add(new GradientStop((Color)ColorConverter.ConvertFromString("#FF35261F"), 0.0));
            maskBrush.GradientStops.Add(new GradientStop((Color)ColorConverter.ConvertFromString("#FF35261F"), 0.58));
            maskBrush.GradientStops.Add(new GradientStop((Color)ColorConverter.ConvertFromString("#0035261F"), 1.0));
            maskBrush.Freeze();
            dc.DrawEllipse(maskBrush, null, new Point(70, 59), 24, 17);
        }
        dc.Pop();

        // 眼睛
        if (EyesHappy || EyesClosed)
        {
            Pen closed = Pn(eye, 2.4);
            if (EyesHappy)
            {
                dc.DrawGeometry(null, closed, ArcGeometry(new Point(53, 56.5), new Point(59, 50.5), new Point(65, 56.5)));
                dc.DrawGeometry(null, closed, ArcGeometry(new Point(75, 56.5), new Point(81, 50.5), new Point(87, 56.5)));
            }
            else
            {
                dc.DrawGeometry(null, closed, ArcGeometry(new Point(53, 54), new Point(59, 58.5), new Point(65, 54)));
                dc.DrawGeometry(null, closed, ArcGeometry(new Point(75, 54), new Point(81, 58.5), new Point(87, 54)));
            }
        }
        else
        {
            DrawKuroEye(dc, 59, 54, eye, body);
            DrawKuroEye(dc, 81, 54, eye, body);
        }

        // 鼻子和嘴
        dc.DrawEllipse(Br(nose), null, new Point(70, 63.5), 2.6, 2.0);
        Pen mp = Pn(mouth, 1.4);
        dc.DrawGeometry(null, mp, ArcGeometry(new Point(70, 65.5), new Point(67, 68.5), new Point(64.5, 66.5)));
        dc.DrawGeometry(null, mp, ArcGeometry(new Point(70, 65.5), new Point(73, 68.5), new Point(75.5, 66.5)));

        // 胡须
        Pen wp = Pn(whisker, 1.1);
        dc.DrawLine(wp, new Point(51, 62), new Point(36, 59));
        dc.DrawLine(wp, new Point(51, 66), new Point(37, 69));
        dc.DrawLine(wp, new Point(89, 62), new Point(104, 59));
        dc.DrawLine(wp, new Point(89, 66), new Point(103, 69));
        dc.Pop();
        dc.Pop();

        DrawKuroKeyboard(dc, leg, paw);

        if (ShowKeyNames && _keyAge < 1.2 && !string.IsNullOrEmpty(_keyLabel))
            DrawKuroKeyBubble(dc, _keyLabel, 1.0 - _keyAge / 1.2, _keyAge);

        if (Paused)
        {
            DrawText(dc, "z", 104, 10, 11, ZBrush, 0.9);
            DrawText(dc, "z", 112, 1, 9, ZBrush, 0.75);
        }
    }

    private void DrawKuroEar(DrawingContext dc, bool right, string earOuter, string earInner, Brush headFill)
    {
        if (right) dc.PushTransform(new ScaleTransform(-1, 1, 70, 0));
        var ear = new StreamGeometry();
        using (StreamGeometryContext ctx = ear.Open())
        {
            ctx.BeginFigure(new Point(48, 43), true, true);
            ctx.LineTo(new Point(46, 16), true, false);
            ctx.QuadraticBezierTo(new Point(50, 17), new Point(65, 33), true, false);
        }
        ear.Freeze();
        dc.DrawGeometry(Br(earOuter), null, ear);

        var inner = new StreamGeometry();
        using (StreamGeometryContext ctx = inner.Open())
        {
            ctx.BeginFigure(new Point(52, 38), true, true);
            ctx.LineTo(new Point(51, 23), true, false);
            ctx.QuadraticBezierTo(new Point(54, 24), new Point(61, 33), true, false);
        }
        inner.Freeze();
        dc.DrawGeometry(Br(earInner), null, inner);
        if (right) dc.Pop();
    }

    private void DrawKuroEye(DrawingContext dc, double cx, double cy, string eyeHex, string bodyHex)
    {
        dc.DrawEllipse(Br(eyeHex), Pn("#33101010", 1.0), new Point(cx, cy), 6.6, 7.6);
        double px = cx + _lookX * 1.5;
        double py = cy + _lookY * 1.2;
        dc.DrawEllipse(Br("#FF141414"), null, new Point(px, py), 2.2, 6.1);
        dc.DrawEllipse(WhiteBrush, null, new Point(px - 2.4, py - 2.8), 1.9, 1.9);
        dc.DrawEllipse(WhiteBrush, null, new Point(px + 2.2, py + 2.4), 0.85, 0.85);
    }

    private void DrawKuroKeyboard(DrawingContext dc, string legHex, string pawHex)
    {
        dc.DrawRoundedRectangle(Br("#FF3A3D45"), null, new Rect(14, 127, 112, 18), 4.5, 4.5);
        var keyBrush = Br("#FFF2F1EC");
        var accentBrush = Br("#FFF2A93B");
        var pressBrush = Br("#FFFFD166");
        int[] accents0 = { 0, 10 };
        int[] accents1 = { 2, 7 };
        for (int i = 0; i < 11; i++)
        {
            Brush b = Array.IndexOf(accents0, i) >= 0 ? accentBrush : keyBrush;
            dc.DrawRoundedRectangle(b, null, new Rect(17 + i * 9.2, 129.3, 7.2, 4.8), 1.4, 1.4);
        }
        for (int i = 0; i < 10; i++)
        {
            Brush b = Array.IndexOf(accents1, i) >= 0 ? accentBrush : keyBrush;
            if (i == 1 && _pawLeft > 0.25) b = pressBrush;
            if (i == 6 && _pawRight > 0.25) b = pressBrush;
            dc.DrawRoundedRectangle(b, null, new Rect(21.6 + i * 9.2, 134.8, 7.2, 4.8), 1.4, 1.4);
        }

        double leftLift = _pawLeft * 7.5;
        double rightLift = _pawRight * 7.5;
        double leftX = 56;
        double rightX = 84;
        if (_reach > 0.01)
        {
            if (_reachDir < 0) leftX -= _reach * 5;
            else rightX += _reach * 5;
        }
        DrawKuroPaw(dc, 57, 99, leftX, 128 - leftLift, legHex, pawHex);
        DrawKuroPaw(dc, 83, 99, rightX, 128 - rightLift, legHex, pawHex);
    }

    private void DrawKuroPaw(DrawingContext dc, double sx, double sy, double px, double py, string legHex, string pawHex)
    {
        dc.DrawLine(Pn(legHex, 10.5), new Point(sx, sy), new Point(px, py));
        dc.DrawEllipse(Br(pawHex), null, new Point(px, py), 7.2, 5.4);
        Pen toe = Pn("#33000000", 1.1);
        dc.DrawLine(toe, new Point(px - 2.2, py + 1.4), new Point(px - 2.2, py + 3.8));
        dc.DrawLine(toe, new Point(px + 2.2, py + 1.4), new Point(px + 2.2, py + 3.8));
    }

    private void DrawBongoCat(DrawingContext dc, double width, double height)
    {
        var full = new Rect(0, 0, width, height);
        dc.DrawImage(GetBongoBitmap("bg"), full);

        if (_bongoKeyAge < 0.18 && _bongoKeyFrame >= 0)
            dc.DrawImage(GetBongoBitmap("key_" + _bongoKeyFrame), full);

        if (_bongoRightAge < 0.16 && _bongoRightFrame >= 0)
            dc.DrawImage(GetBongoBitmap("rh_" + _bongoRightFrame), full);
        else
            dc.DrawImage(GetBongoBitmap("rh_up"), full);

        if (_bongoLeftAge < 0.16 && _bongoLeftFrame >= 0)
            dc.DrawImage(GetBongoBitmap("lh_" + _bongoLeftFrame), full);
        else
            dc.DrawImage(GetBongoBitmap("lh_up"), full);

        if (_bongoFaceAge < 2.8 && _bongoFaceFrame >= 0)
        {
            double alpha = _bongoFaceAge < 2.4 ? 1.0 : Math.Clamp((2.8 - _bongoFaceAge) / 0.4, 0, 1);
            dc.PushOpacity(alpha);
            dc.DrawImage(GetBongoBitmap("face_" + _bongoFaceFrame), full);
            dc.Pop();
        }

        if (ShowKeyNames && _keyAge < 1.2 && !string.IsNullOrEmpty(_keyLabel))
            DrawBongoKeyBubble(dc, _keyLabel, 1.0 - _keyAge / 1.2, _keyAge);

        if (Paused)
        {
            DrawText(dc, "z", 10, 6, 11, ZBrush, 0.9);
            DrawText(dc, "z", 18, 0, 9, ZBrush, 0.75);
        }
    }

    private void DrawBongoKeyBubble(DrawingContext dc, string text, double alpha, double age)
    {
        double ppd = VisualTreeHelper.GetDpi(this).PixelsPerDip;
        var formatted = new FormattedText(text, CultureInfo.CurrentUICulture, FlowDirection.LeftToRight,
            UiTypeface, 12.5, WhiteBrush, ppd);
        double w = Math.Max(26, formatted.Width + 16);
        double h = 19;
        double x = 8;
        double y = Math.Max(0.5, 6 - age * 4);
        double opacity = Math.Clamp(alpha * 1.6, 0, 1);
        dc.PushOpacity(opacity);
        dc.DrawRoundedRectangle(BubbleBrush, new Pen(BubbleBorderBrush, 1.0), new Rect(x, y, w, h), 9, 9);
        dc.DrawText(formatted, new Point(x + (w - formatted.Width) / 2, y + (h - formatted.Height) / 2));
        dc.Pop();
    }

    private static BitmapImage GetBongoBitmap(string name)
    {
        if (BongoBitmaps.TryGetValue(name, out BitmapImage? cached)) return cached;
        var image = new BitmapImage();
        image.BeginInit();
        image.UriSource = new Uri($"pack://application:,,,/data/bongocat/{name}.png", UriKind.Absolute);
        image.CacheOption = BitmapCacheOption.OnLoad;
        image.EndInit();
        image.Freeze();
        BongoBitmaps[name] = image;
        return image;
    }

    private void DrawPetAccessories(DrawingContext dc, double width, double height)
    {
        if (_showFestivalWeather && _festival != CatPetFestival.None)
            DrawFestivalOutfit(dc, width, height);
        if (_showFestivalWeather)
        {
            if (_weather == CatPetWeather.Rain || _weather == CatPetWeather.Thunder)
                DrawUmbrella(dc, width, height);
            else if (_weather == CatPetWeather.Snow)
                DrawScarf(dc, width, height);
            if (_weather == CatPetWeather.Thunder)
                DrawThunderBolt(dc, width, height);
        }
        if (_showProps)
        {
            if (_period == PetTimePeriod.Morning)
                DrawCoffee(dc, width, height);
            else if (_period == PetTimePeriod.Afternoon)
                DrawWater(dc, width, height);
            else if (_period == PetTimePeriod.Night)
                DrawLantern(dc, width, height);
        }
    }

    private void DrawInteractionOverlay(DrawingContext dc, double width, double height)
    {
        if (_dozeAge > 0)
            DrawDozeZzz(dc, width, height);
        if (_feedAge > 0)
            DrawFishTreat(dc, width, height);
        if (_petAge > 0)
            DrawHearts(dc, width, height);
        if (_action != PetAction.None)
            DrawActionEffects(dc, width, height);
        DrawKeyNameOverlay(dc, width, height);
        bool speaking = _speechAge < SpeechDuration && !string.IsNullOrEmpty(_speechText);
        if (speaking)
            DrawSpeechBubble(dc, width, height, _speechText, _speechAge);
        else if (_showMood && !_dragging && _mood != CatPetMood.Calm && _action == PetAction.None)
            DrawMoodBadge(dc, width, height);
    }

    private void DrawThunderBolt(DrawingContext dc, double width, double height)
    {
        double pulse = 0.55 + 0.45 * Math.Sin(_time * 7.0);
        if (pulse <= 0.1) return;
        double x = width * 0.18;
        double y = height * 0.07;
        double s = width / 120.0;
        var bolt = new StreamGeometry();
        using (StreamGeometryContext ctx = bolt.Open())
        {
            ctx.BeginFigure(new Point(x, y), true, true);
            ctx.LineTo(new Point(x + 9 * s, y), true, false);
            ctx.LineTo(new Point(x + 4 * s, y + 11 * s), true, false);
            ctx.LineTo(new Point(x + 10 * s, y + 11 * s), true, false);
            ctx.LineTo(new Point(x + 2 * s, y + 26 * s), true, false);
            ctx.LineTo(new Point(x + 5 * s, y + 15 * s), true, false);
            ctx.LineTo(new Point(x - 1 * s, y + 15 * s), true, false);
        }
        bolt.Freeze();
        dc.PushOpacity(Math.Clamp(pulse, 0, 1));
        dc.DrawGeometry(Br("#FFFFE27A"), Pn("#FFB98A2E", 1.0), bolt);
        dc.Pop();
    }

    private void DrawFestivalOutfit(DrawingContext dc, double width, double height)
    {
        if (_festival == CatPetFestival.Christmas)
        {
            double cx = width * 0.5;
            double baseY = height * 0.215;
            double hatW = width * 0.36;
            double hatH = height * 0.24;
            dc.PushTransform(new RotateTransform(-7, cx, baseY));
            var hat = new StreamGeometry();
            using (StreamGeometryContext ctx = hat.Open())
            {
                ctx.BeginFigure(new Point(cx - hatW * 0.42, baseY), true, true);
                ctx.QuadraticBezierTo(new Point(cx - hatW * 0.15, baseY - hatH * 0.75), new Point(cx + hatW * 0.34, baseY - hatH * 0.82), true, false);
                ctx.QuadraticBezierTo(new Point(cx + hatW * 0.20, baseY - hatH * 0.35), new Point(cx + hatW * 0.48, baseY), true, false);
            }
            hat.Freeze();
            Pen edge = Pn("#FF9E2C2C", 1.4);
            dc.DrawGeometry(Br("#FFE04B4B"), edge, hat);
            dc.DrawRoundedRectangle(Br("#FFFFFBF5"), edge,
                new Rect(cx - hatW * 0.56, baseY - hatH * 0.10, hatW * 1.12, hatH * 0.24), hatH * 0.12, hatH * 0.12);
            dc.DrawEllipse(Br("#FFFFFBF5"), edge, new Point(cx + hatW * 0.36, baseY - hatH * 0.88), hatW * 0.13, hatW * 0.13);
            dc.Pop();
        }
        else if (_festival == CatPetFestival.SpringFestival)
        {
            DrawScarf(dc, width, height);
            double px = width * 0.63;
            double py = height * 0.68;
            double s = width * 0.085;
            var diamond = new StreamGeometry();
            using (StreamGeometryContext ctx = diamond.Open())
            {
                ctx.BeginFigure(new Point(px, py - s), true, true);
                ctx.LineTo(new Point(px + s * 0.85, py), true, false);
                ctx.LineTo(new Point(px, py + s), true, false);
                ctx.LineTo(new Point(px - s * 0.85, py), true, false);
            }
            diamond.Freeze();
            dc.DrawGeometry(Br("#FFE04B4B"), Pn("#FFC9A227", 1.4), diamond);
            DrawText(dc, "福", px - s * 0.42, py - s * 0.52, Math.Clamp(s * 1.0, 7, 12), Br("#FFFFE9A8"), 1.0);
        }
        else if (_festival == CatPetFestival.MidAutumn)
        {
            double cx = width * 0.5;
            double topY = height * 0.205;
            double earW = width * 0.105;
            double earH = height * 0.22;
            Pen edge = Pn("#FFBFA28A", 1.5);
            for (int i = -1; i <= 1; i += 2)
            {
                dc.PushTransform(new RotateTransform(i * 16, cx + i * width * 0.11, topY));
                dc.DrawGeometry(Br("#FFFFFBF5"), edge, new EllipseGeometry(new Point(cx + i * width * 0.11, topY - earH * 0.35), earW, earH * 0.62));
                dc.DrawGeometry(Br("#FFF7BECB"), null, new EllipseGeometry(new Point(cx + i * width * 0.11, topY - earH * 0.33), earW * 0.5, earH * 0.38));
                dc.Pop();
            }
        }
    }

    private void DrawActionEffects(DrawingContext dc, double width, double height)
    {
        double t = Math.Clamp(_actionAge / Math.Max(0.01, _actionDuration), 0, 1);
        double bell = Math.Sin(Math.PI * t);
        switch (_action)
        {
            case PetAction.Stretch:
            case PetAction.Groom:
            case PetAction.EarFlick:
                DrawSparkles(dc, width, height, t);
                break;
            case PetAction.Sneeze:
            {
                if (t <= 0.34) break;
                double alpha = Math.Clamp(1.0 - (t - 0.5) / 0.5, 0, 1);
                DrawBurstText(dc, "阿嚏!", width * 0.66, height * (0.20 - 0.04 * (t - 0.34)), Math.Clamp(width * 0.095, 10, 15), alpha);
                break;
            }
            case PetAction.Startle:
                DrawBurstText(dc, "!", width * 0.72, height * (0.16 - 0.05 * bell), Math.Clamp(width * 0.16, 16, 26), Math.Clamp(bell * 1.8, 0, 1));
                break;
            case PetAction.TailChase:
                DrawSwirl(dc, width, height, t);
                break;
            case PetAction.Roll:
                DrawDustPuffs(dc, width, height, t);
                break;
        }
    }

    private void DrawSparkles(DrawingContext dc, double width, double height, double t)
    {
        double[] offsets = { -0.26, 0.02, 0.28 };
        for (int i = 0; i < offsets.Length; i++)
        {
            double k = Math.Clamp(t * 1.15 - i * 0.08, 0, 1);
            double alpha = Math.Sin(Math.PI * k);
            double x = width * (0.5 + offsets[i]);
            double y = height * (0.34 - 0.12 * k) + Math.Sin(_time * 5.0 + i) * height * 0.015;
            DrawSparkle(dc, x, y, width * (i == 1 ? 0.05 : 0.036), i == 1 ? Br("#FFFFE27A") : Br("#FFFFF3B0"), alpha * 0.95);
        }
    }

    private static void DrawSparkle(DrawingContext dc, double cx, double cy, double r, Brush brush, double alpha)
    {
        if (alpha <= 0.01) return;
        var geo = new StreamGeometry();
        using (StreamGeometryContext ctx = geo.Open())
        {
            ctx.BeginFigure(new Point(cx, cy - r), true, true);
            ctx.QuadraticBezierTo(new Point(cx + r * 0.18, cy - r * 0.18), new Point(cx + r, cy), true, false);
            ctx.QuadraticBezierTo(new Point(cx + r * 0.18, cy + r * 0.18), new Point(cx, cy + r), true, false);
            ctx.QuadraticBezierTo(new Point(cx - r * 0.18, cy + r * 0.18), new Point(cx - r, cy), true, false);
            ctx.QuadraticBezierTo(new Point(cx - r * 0.18, cy - r * 0.18), new Point(cx, cy - r), true, false);
        }
        geo.Freeze();
        dc.PushOpacity(alpha);
        dc.DrawGeometry(brush, null, geo);
        dc.Pop();
    }

    private void DrawBurstText(DrawingContext dc, string text, double cx, double cy, double fontSize, double alpha)
    {
        if (alpha <= 0.01) return;
        double ppd = VisualTreeHelper.GetDpi(this).PixelsPerDip;
        var formatted = new FormattedText(text, CultureInfo.CurrentUICulture, FlowDirection.LeftToRight, UiTypeface, fontSize, WhiteBrush, ppd);
        double w = formatted.Width + fontSize * 0.9;
        double h = formatted.Height + fontSize * 0.45;
        double x = cx - w / 2;
        double y = cy - h / 2;
        dc.PushOpacity(Math.Clamp(alpha, 0, 1));
        dc.DrawRoundedRectangle(BubbleBrush, new Pen(BubbleBorderBrush, 1.0), new Rect(x, y, w, h), h * 0.45, h * 0.45);
        dc.DrawText(formatted, new Point(x + (w - formatted.Width) / 2, y + (h - formatted.Height) / 2));
        dc.Pop();
    }

    private void DrawSwirl(DrawingContext dc, double width, double height, double t)
    {
        double alpha = Math.Sin(Math.PI * Math.Clamp(t, 0, 1)) * 0.85;
        if (alpha <= 0.02) return;
        Pen pen = Pn("#CCFFF3B0", Math.Max(1.4, width * 0.018));
        for (int i = 0; i < 2; i++)
        {
            double phase = _time * 6.0 + i * Math.PI;
            double rx = width * (0.36 + i * 0.05);
            double ry = height * (0.12 + i * 0.02);
            double cx = width * 0.5;
            double cy = height * 0.74;
            var geo = new StreamGeometry();
            using (StreamGeometryContext ctx = geo.Open())
            {
                Point start = new(cx + Math.Cos(phase) * rx, cy + Math.Sin(phase) * ry);
                Point mid = new(cx + Math.Cos(phase + 1.0) * rx, cy + Math.Sin(phase + 1.0) * ry);
                Point end = new(cx + Math.Cos(phase + 2.0) * rx, cy + Math.Sin(phase + 2.0) * ry);
                ctx.BeginFigure(start, false, false);
                ctx.QuadraticBezierTo(mid, end, true, false);
            }
            geo.Freeze();
            dc.PushOpacity(alpha);
            dc.DrawGeometry(null, pen, geo);
            dc.Pop();
        }
    }

    private void DrawDustPuffs(DrawingContext dc, double width, double height, double t)
    {
        for (int i = 0; i < 3; i++)
        {
            double k = Math.Clamp(t * 1.4 - i * 0.12, 0, 1);
            double alpha = Math.Sin(Math.PI * k) * 0.6;
            if (alpha <= 0.02) continue;
            double side = i % 2 == 0 ? -1 : 1;
            double x = width * (0.5 + side * (0.28 + 0.12 * k));
            double y = height * (0.86 - 0.08 * k);
            dc.PushOpacity(alpha);
            dc.DrawEllipse(Br("#FFF3E9DC"), null, new Point(x, y), width * (0.03 + 0.02 * k), height * (0.018 + 0.012 * k));
            dc.Pop();
        }
    }

    private void DrawMoodBadge(DrawingContext dc, double width, double height)
    {
        if (_mood == CatPetMood.Happy)
        {
            DrawHeart(dc, width * 0.84, height * 0.14 + Math.Sin(_time * 3.0) * height * 0.012, width * 0.055, HeartBrush);
            return;
        }
        string? text = _mood switch
        {
            CatPetMood.Hungry => "饿了~",
            CatPetMood.Lonely => "想你了…",
            CatPetMood.Bored => "好无聊…",
            CatPetMood.Sleepy => "困…",
            _ => null,
        };
        if (text == null) return;
        double ppd = VisualTreeHelper.GetDpi(this).PixelsPerDip;
        double fontSize = Math.Clamp(width * 0.072, 8.5, 12.5);
        var formatted = new FormattedText(text, CultureInfo.CurrentUICulture, FlowDirection.LeftToRight, UiTypeface, fontSize, WhiteBrush, ppd);
        double w = formatted.Width + 12;
        double h = formatted.Height + 6;
        double x = width - w - 2;
        double y = 2;
        dc.PushOpacity(0.72 + 0.22 * Math.Sin(_time * 2.2));
        dc.DrawRoundedRectangle(BubbleBrush, new Pen(BubbleBorderBrush, 0.9), new Rect(x, y, w, h), h * 0.5, h * 0.5);
        dc.DrawText(formatted, new Point(x + 6, y + (h - formatted.Height) / 2));
        dc.Pop();
    }

    private void DrawUmbrella(DrawingContext dc, double width, double height)
    {
        double cx = width * 0.78;
        double cy = height * 0.30;
        double r = width * 0.27;
        dc.PushTransform(new RotateTransform(-8, cx, cy + height * 0.25));

        var handle = new StreamGeometry();
        using (StreamGeometryContext ctx = handle.Open())
        {
            ctx.BeginFigure(new Point(cx, cy), false, false);
            ctx.LineTo(new Point(cx, height * 0.80), true, false);
            ctx.QuadraticBezierTo(new Point(cx, height * 0.86), new Point(cx - width * 0.06, height * 0.84), true, false);
        }
        handle.Freeze();
        dc.DrawGeometry(null, Pn("#FF8D6E4F", 2.0), handle);

        var canopy = new StreamGeometry();
        using (StreamGeometryContext ctx = canopy.Open())
        {
            ctx.BeginFigure(new Point(cx - r, cy), true, true);
            ctx.QuadraticBezierTo(new Point(cx, cy - r * 1.35), new Point(cx + r, cy), true, false);
            ctx.QuadraticBezierTo(new Point(cx + r * 0.5, cy + r * 0.16), new Point(cx, cy), true, false);
            ctx.QuadraticBezierTo(new Point(cx - r * 0.5, cy + r * 0.16), new Point(cx - r, cy), true, false);
        }
        canopy.Freeze();
        var canopyFill = new LinearGradientBrush(
            (Color)ColorConverter.ConvertFromString("#FF74B6EC"),
            (Color)ColorConverter.ConvertFromString("#FF3F7EC4"), 90);
        canopyFill.Freeze();
        dc.DrawGeometry(canopyFill, Pn("#FF2E5E97", 1.2), canopy);

        Pen rib = Pn("#99FFFFFF", 0.9);
        dc.DrawLine(rib, new Point(cx, cy - r * 0.62), new Point(cx - r * 0.55, cy - r * 0.08));
        dc.DrawLine(rib, new Point(cx, cy - r * 0.62), new Point(cx + r * 0.55, cy - r * 0.08));
        dc.DrawLine(rib, new Point(cx, cy - r * 0.62), new Point(cx, cy));

        Pen drop = Pn("#B3BFE3FF", 1.1);
        dc.DrawLine(drop, new Point(cx - r - width * 0.06, cy + r * 0.35), new Point(cx - r - width * 0.08, cy + r * 0.55));
        dc.DrawLine(drop, new Point(cx + r + width * 0.05, cy + r * 0.25), new Point(cx + r + width * 0.03, cy + r * 0.45));
        dc.Pop();
    }

    private void DrawScarf(DrawingContext dc, double width, double height)
    {
        double neckY = _skin == CatPetSkin.BongoCat ? height * 0.46
            : _skin == CatPetSkin.PixelCat ? height * 0.50
            : IsKuroSkin(_skin) ? height * 0.55 : height * 0.60;
        double bandW = width * (_skin == CatPetSkin.BongoCat ? 0.50 : 0.58);
        double bandH = Math.Max(7, height * 0.07);
        double x = width * 0.5 - bandW / 2;
        var fill = new LinearGradientBrush(
            (Color)ColorConverter.ConvertFromString("#FFE66054"),
            (Color)ColorConverter.ConvertFromString("#FFB93B34"), 90);
        fill.Freeze();
        Pen edge = Pn("#FF8E2A26", 1.1);

        dc.PushTransform(new RotateTransform(-10, x + bandW * 0.22, neckY + bandH * 0.4));
        dc.DrawRoundedRectangle(fill, edge, new Rect(x + bandW * 0.12, neckY + bandH * 0.35, width * 0.11, height * 0.20), width * 0.04, width * 0.04);
        Pen fringe = Pn("#FFFFE3D6", 1.1);
        double fx = x + bandW * 0.12 + width * 0.03;
        double fy = neckY + bandH * 0.35 + height * 0.20;
        dc.DrawLine(fringe, new Point(fx, fy), new Point(fx, fy + height * 0.035));
        dc.DrawLine(fringe, new Point(fx + width * 0.035, fy), new Point(fx + width * 0.035, fy + height * 0.035));
        dc.Pop();

        dc.DrawRoundedRectangle(fill, edge, new Rect(x, neckY, bandW, bandH), bandH * 0.5, bandH * 0.5);
        Pen stripe = Pn("#CCFFF1E8", 1.6);
        dc.DrawLine(stripe, new Point(x + bandW * 0.25, neckY + bandH * 0.25), new Point(x + bandW * 0.25, neckY + bandH * 0.75));
        dc.DrawLine(stripe, new Point(x + bandW * 0.75, neckY + bandH * 0.25), new Point(x + bandW * 0.75, neckY + bandH * 0.75));
    }

    private void DrawCoffee(DrawingContext dc, double width, double height)
    {
        switch (_propVariant)
        {
            case 1: DrawCoffeeTakeaway(dc, width, height); break;
            case 2: DrawCoffeeLatte(dc, width, height); break;
            case 3: DrawCoffeeEspresso(dc, width, height); break;
            case 4: DrawCoffeeIced(dc, width, height); break;
            case 5: DrawCoffeeCappuccino(dc, width, height); break;
            case 6: DrawCoffeeMoka(dc, width, height); break;
            case 7: DrawCoffeeDrip(dc, width, height); break;
            default: DrawCoffeeCeramic(dc, width, height); break;
        }
    }

    private void DrawSteam(DrawingContext dc, double width, double height, double cx, double topY, double cupW, double cupH)
    {
        for (int i = 0; i < 3; i++)
        {
            double phase = (_time * 0.35 + i * 0.33) % 1.0;
            double alpha = Math.Sin(Math.PI * phase) * 0.55;
            if (alpha <= 0.02) continue;
            double sx = cx + (i - 1) * cupW * 0.26 + Math.Sin(_time * 1.6 + i) * width * 0.012;
            double sy = topY - cupH * 0.12 - phase * cupH * 0.65;
            var steam = new StreamGeometry();
            using (StreamGeometryContext ctx = steam.Open())
            {
                ctx.BeginFigure(new Point(sx, sy), false, false);
                ctx.QuadraticBezierTo(new Point(sx - cupW * 0.16, sy - cupH * 0.18), new Point(sx, sy - cupH * 0.34), true, false);
                ctx.QuadraticBezierTo(new Point(sx + cupW * 0.16, sy - cupH * 0.5), new Point(sx, sy - cupH * 0.68), true, false);
            }
            steam.Freeze();
            dc.PushOpacity(alpha);
            dc.DrawGeometry(null, Pn("#CCFFFFFF", Math.Max(1.0, width * 0.011)), steam);
            dc.Pop();
        }
    }

    private void DrawCoffeeCeramic(DrawingContext dc, double width, double height)
    {
        double cx = width * 0.18;
        double baseY = height * 0.80;
        double cupW = width * 0.17;
        double cupH = height * 0.125;
        double topY = baseY - cupH;
        Pen edge = Pn("#FFB08B6A", 1.4);
        DrawSteam(dc, width, height, cx, topY, cupW, cupH);

        // 碟子
        dc.DrawEllipse(Br("#FFF3ECE2"), edge, new Point(cx, baseY), cupW * 0.82, cupH * 0.16);

        // 杯把
        var handle = new StreamGeometry();
        using (StreamGeometryContext ctx = handle.Open())
        {
            ctx.BeginFigure(new Point(cx + cupW * 0.36, topY + cupH * 0.28), false, false);
            ctx.QuadraticBezierTo(new Point(cx + cupW * 0.82, topY + cupH * 0.34), new Point(cx + cupW * 0.72, topY + cupH * 0.62), true, false);
            ctx.QuadraticBezierTo(new Point(cx + cupW * 0.62, topY + cupH * 0.82), new Point(cx + cupW * 0.30, topY + cupH * 0.76), true, false);
        }
        handle.Freeze();
        dc.DrawGeometry(null, Pn("#FFB08B6A", Math.Max(2.4, width * 0.03)), handle);

        // 杯身
        var body = new StreamGeometry();
        using (StreamGeometryContext ctx = body.Open())
        {
            ctx.BeginFigure(new Point(cx - cupW * 0.48, topY), true, true);
            ctx.LineTo(new Point(cx + cupW * 0.48, topY), true, false);
            ctx.QuadraticBezierTo(new Point(cx + cupW * 0.44, baseY - cupH * 0.06), new Point(cx + cupW * 0.30, baseY - cupH * 0.02), true, false);
            ctx.LineTo(new Point(cx - cupW * 0.30, baseY - cupH * 0.02), true, false);
            ctx.QuadraticBezierTo(new Point(cx - cupW * 0.44, baseY - cupH * 0.06), new Point(cx - cupW * 0.48, topY), true, false);
        }
        body.Freeze();
        dc.DrawGeometry(Br("#FFFFF9F0"), edge, body);

        // 咖啡液面与杯沿
        dc.DrawEllipse(Br("#FF7A4A2E"), Pn("#FF5E3720", 1.0), new Point(cx, topY), cupW * 0.43, cupH * 0.15);
        dc.DrawEllipse(Br("#FF9A5F3C"), null, new Point(cx - cupW * 0.10, topY - cupH * 0.03), cupW * 0.16, cupH * 0.05);
    }

    private void DrawCoffeeTakeaway(DrawingContext dc, double width, double height)
    {
        double cx = width * 0.18;
        double baseY = height * 0.80;
        double cupW = width * 0.16;
        double cupH = height * 0.20;
        double topY = baseY - cupH;
        Pen edge = Pn("#FFB9A28C", 1.4);
        DrawSteam(dc, width, height, cx, topY - height * 0.03, cupW, cupH * 0.7);

        // 纸杯杯身
        var cup = new StreamGeometry();
        using (StreamGeometryContext ctx = cup.Open())
        {
            ctx.BeginFigure(new Point(cx - cupW * 0.44, topY), true, true);
            ctx.LineTo(new Point(cx + cupW * 0.44, topY), true, false);
            ctx.LineTo(new Point(cx + cupW * 0.30, baseY), true, false);
            ctx.LineTo(new Point(cx - cupW * 0.30, baseY), true, false);
        }
        cup.Freeze();
        dc.DrawGeometry(Br("#FFFFFBF4"), edge, cup);

        // 隔热杯套
        double sleeveTop = topY + cupH * 0.32;
        double sleeveBottom = topY + cupH * 0.72;
        var sleeve = new StreamGeometry();
        using (StreamGeometryContext ctx = sleeve.Open())
        {
            ctx.BeginFigure(new Point(cx - cupW * 0.39, sleeveTop), true, true);
            ctx.LineTo(new Point(cx + cupW * 0.39, sleeveTop), true, false);
            ctx.LineTo(new Point(cx + cupW * 0.33, sleeveBottom), true, false);
            ctx.LineTo(new Point(cx - cupW * 0.33, sleeveBottom), true, false);
        }
        sleeve.Freeze();
        dc.DrawGeometry(Br("#FFC98B5E"), Pn("#FF9E6A42", 1.0), sleeve);
        dc.DrawRoundedRectangle(Br("#FFFFF1DC"), null, new Rect(cx - cupW * 0.09, sleeveTop + cupH * 0.11, cupW * 0.18, cupH * 0.14), 2, 2);

        // 杯盖
        dc.DrawRoundedRectangle(Br("#FFFFFBF4"), edge, new Rect(cx - cupW * 0.52, topY - cupH * 0.14, cupW * 1.04, cupH * 0.18), cupH * 0.08, cupH * 0.08);
        dc.DrawRoundedRectangle(Br("#FFF0E6D8"), edge, new Rect(cx - cupW * 0.34, topY - cupH * 0.22, cupW * 0.68, cupH * 0.10), cupH * 0.05, cupH * 0.05);
        dc.DrawEllipse(Br("#FF6B4A35"), null, new Point(cx + cupW * 0.20, topY - cupH * 0.15), cupW * 0.055, cupH * 0.035);
    }

    private void DrawCoffeeLatte(DrawingContext dc, double width, double height)
    {
        double cx = width * 0.18;
        double baseY = height * 0.80;
        double glassW = width * 0.15;
        double glassH = height * 0.21;
        double topY = baseY - glassH;
        Pen edge = Pn("#FFB08B6A", 1.3);
        DrawSteam(dc, width, height, cx, topY, glassW, glassH * 0.6);

        // 玻璃杯身
        var glass = new StreamGeometry();
        using (StreamGeometryContext ctx = glass.Open())
        {
            ctx.BeginFigure(new Point(cx - glassW * 0.46, topY), true, true);
            ctx.LineTo(new Point(cx + glassW * 0.46, topY), true, false);
            ctx.LineTo(new Point(cx + glassW * 0.34, baseY - glassH * 0.05), true, false);
            ctx.QuadraticBezierTo(new Point(cx, baseY), new Point(cx - glassW * 0.34, baseY - glassH * 0.05), true, false);
        }
        glass.Freeze();
        dc.DrawGeometry(Br("#FFFFF9F0"), edge, glass);

        // 咖啡层
        var coffee = new StreamGeometry();
        using (StreamGeometryContext ctx = coffee.Open())
        {
            double y1 = topY + glassH * 0.22;
            ctx.BeginFigure(new Point(cx - glassW * 0.41, y1), true, true);
            ctx.LineTo(new Point(cx + glassW * 0.41, y1), true, false);
            ctx.LineTo(new Point(cx + glassW * 0.31, baseY - glassH * 0.28), true, false);
            ctx.QuadraticBezierTo(new Point(cx, baseY - glassH * 0.23), new Point(cx - glassW * 0.31, baseY - glassH * 0.28), true, false);
        }
        coffee.Freeze();
        dc.DrawGeometry(Br("#FFB07A4E"), null, coffee);

        // 奶泡顶层与爱心拉花
        dc.DrawEllipse(Br("#FFFFF7E8"), Pn("#FFD8C3A8", 1.0), new Point(cx, topY), glassW * 0.43, glassH * 0.08);
        DrawHeart(dc, cx, topY - glassH * 0.005, glassW * 0.14, Br("#FFB07A4E"));
        dc.DrawLine(Pn("#99FFFFFF", Math.Max(1.1, width * 0.012)),
            new Point(cx - glassW * 0.30, topY + glassH * 0.14),
            new Point(cx - glassW * 0.24, baseY - glassH * 0.16));
    }

    private void DrawCoffeeEspresso(DrawingContext dc, double width, double height)
    {
        double cx = width * 0.18;
        double baseY = height * 0.80;
        double cupW = width * 0.14;
        double cupH = height * 0.105;
        double topY = baseY - cupH;
        Pen edge = Pn("#FF8E6A4A", 1.3);
        DrawSteam(dc, width, height, cx, topY, cupW * 0.8, cupH);

        // 小碟
        dc.DrawEllipse(Br("#FFF6EFE4"), edge, new Point(cx, baseY), cupW * 0.95, cupH * 0.18);
        // 杯把
        var handle = new StreamGeometry();
        using (StreamGeometryContext ctx = handle.Open())
        {
            ctx.BeginFigure(new Point(cx + cupW * 0.38, topY + cupH * 0.24), false, false);
            ctx.QuadraticBezierTo(new Point(cx + cupW * 0.78, topY + cupH * 0.3), new Point(cx + cupW * 0.66, topY + cupH * 0.6), true, false);
            ctx.QuadraticBezierTo(new Point(cx + cupW * 0.55, topY + cupH * 0.8), new Point(cx + cupW * 0.32, topY + cupH * 0.74), true, false);
        }
        handle.Freeze();
        dc.DrawGeometry(null, Pn("#FF8E6A4A", Math.Max(2.2, width * 0.028)), handle);
        // 杯身
        var body = new StreamGeometry();
        using (StreamGeometryContext ctx = body.Open())
        {
            ctx.BeginFigure(new Point(cx - cupW * 0.50, topY), true, true);
            ctx.LineTo(new Point(cx + cupW * 0.50, topY), true, false);
            ctx.QuadraticBezierTo(new Point(cx + cupW * 0.44, baseY - cupH * 0.02), new Point(cx + cupW * 0.28, baseY - cupH * 0.02), true, false);
            ctx.LineTo(new Point(cx - cupW * 0.28, baseY - cupH * 0.02), true, false);
            ctx.QuadraticBezierTo(new Point(cx - cupW * 0.44, baseY - cupH * 0.02), new Point(cx - cupW * 0.50, topY), true, false);
        }
        body.Freeze();
        dc.DrawGeometry(Br("#FFFFF6EC"), edge, body);
        // 浓缩咖啡与油脂
        dc.DrawEllipse(Br("#FF5A321C"), Pn("#FF3E2112", 1.0), new Point(cx, topY), cupW * 0.44, cupH * 0.16);
        dc.DrawEllipse(Br("#FFC68A4E"), null, new Point(cx - cupW * 0.08, topY - cupH * 0.02), cupW * 0.20, cupH * 0.06);
        // 方糖
        dc.DrawRoundedRectangle(Br("#FFFFFBF2"), Pn("#FFD8C3A8", 1.0), new Rect(cx + cupW * 0.62, baseY - cupH * 0.30, cupW * 0.26, cupW * 0.22), 2, 2);
    }

    private void DrawCoffeeIced(DrawingContext dc, double width, double height)
    {
        double cx = width * 0.18;
        double baseY = height * 0.80;
        double gw = width * 0.15;
        double gh = height * 0.23;
        double topY = baseY - gh;
        Pen edge = Pn("#FF9AA8B8", 1.3);

        // 深色咖啡
        var coffee = new StreamGeometry();
        using (StreamGeometryContext ctx = coffee.Open())
        {
            double wy = topY + gh * 0.16;
            ctx.BeginFigure(new Point(cx - gw * 0.43, wy), true, true);
            ctx.QuadraticBezierTo(new Point(cx, wy - gh * 0.04), new Point(cx + gw * 0.43, wy), true, false);
            ctx.LineTo(new Point(cx + gw * 0.33, baseY - gh * 0.05), true, false);
            ctx.QuadraticBezierTo(new Point(cx, baseY), new Point(cx - gw * 0.33, baseY - gh * 0.05), true, false);
        }
        coffee.Freeze();
        dc.DrawGeometry(Br("#FF6B4226"), null, coffee);

        // 冰块
        for (int i = 0; i < 3; i++)
        {
            double ix = cx + gw * (i == 1 ? 0.08 : -0.18 + i * 0.02);
            double iy = topY + gh * (0.28 + i * 0.15);
            dc.PushTransform(new RotateTransform(-10 + i * 12, ix, iy));
            dc.DrawRoundedRectangle(Br("#99D9C2A8"), Pn("#CCFFFFFF", 1.0), new Rect(ix - gw * 0.11, iy - gw * 0.09, gw * 0.22, gw * 0.18), 2, 2);
            dc.Pop();
        }
        // 吸管
        dc.DrawLine(Pn("#FFE0705A", Math.Max(2.2, width * 0.022)), new Point(cx + gw * 0.18, topY + gh * 0.16), new Point(cx + gw * 0.44, topY - gh * 0.26));

        // 杯身
        var glass = new StreamGeometry();
        using (StreamGeometryContext ctx = glass.Open())
        {
            ctx.BeginFigure(new Point(cx - gw * 0.46, topY), true, true);
            ctx.LineTo(new Point(cx + gw * 0.46, topY), true, false);
            ctx.LineTo(new Point(cx + gw * 0.33, baseY - gh * 0.05), true, false);
            ctx.QuadraticBezierTo(new Point(cx, baseY), new Point(cx - gw * 0.33, baseY - gh * 0.05), true, false);
        }
        glass.Freeze();
        dc.DrawGeometry(Br("#1AFFFFFF"), edge, glass);
        dc.DrawEllipse(null, edge, new Point(cx, topY), gw * 0.46, gh * 0.065);
        dc.DrawLine(Pn("#99FFFFFF", Math.Max(1.2, width * 0.013)),
            new Point(cx - gw * 0.30, topY + gh * 0.16),
            new Point(cx - gw * 0.24, baseY - gh * 0.18));
    }

    private void DrawCoffeeCappuccino(DrawingContext dc, double width, double height)
    {
        double cx = width * 0.18;
        double baseY = height * 0.80;
        double cupW = width * 0.19;
        double cupH = height * 0.11;
        double topY = baseY - cupH;
        Pen edge = Pn("#FFB08B6A", 1.4);
        DrawSteam(dc, width, height, cx, topY - cupH * 0.15, cupW, cupH * 0.9);

        // 碟
        dc.DrawEllipse(Br("#FFF3ECE2"), edge, new Point(cx, baseY), cupW * 0.85, cupH * 0.17);
        // 杯把
        var handle = new StreamGeometry();
        using (StreamGeometryContext ctx = handle.Open())
        {
            ctx.BeginFigure(new Point(cx + cupW * 0.36, topY + cupH * 0.30), false, false);
            ctx.QuadraticBezierTo(new Point(cx + cupW * 0.80, topY + cupH * 0.36), new Point(cx + cupW * 0.68, topY + cupH * 0.64), true, false);
            ctx.QuadraticBezierTo(new Point(cx + cupW * 0.58, topY + cupH * 0.82), new Point(cx + cupW * 0.28, topY + cupH * 0.76), true, false);
        }
        handle.Freeze();
        dc.DrawGeometry(null, Pn("#FFB08B6A", Math.Max(2.4, width * 0.03)), handle);
        // 宽杯身
        var body = new StreamGeometry();
        using (StreamGeometryContext ctx = body.Open())
        {
            ctx.BeginFigure(new Point(cx - cupW * 0.50, topY), true, true);
            ctx.LineTo(new Point(cx + cupW * 0.50, topY), true, false);
            ctx.QuadraticBezierTo(new Point(cx + cupW * 0.44, baseY - cupH * 0.04), new Point(cx + cupW * 0.26, baseY - cupH * 0.02), true, false);
            ctx.LineTo(new Point(cx - cupW * 0.26, baseY - cupH * 0.02), true, false);
            ctx.QuadraticBezierTo(new Point(cx - cupW * 0.44, baseY - cupH * 0.04), new Point(cx - cupW * 0.50, topY), true, false);
        }
        body.Freeze();
        dc.DrawGeometry(Br("#FFFFF9F0"), edge, body);
        // 奶泡穹顶
        dc.DrawEllipse(Br("#FFFFF7E8"), Pn("#FFD8C3A8", 1.0), new Point(cx, topY), cupW * 0.45, cupH * 0.20);
        dc.DrawEllipse(Br("#FFFFFDF6"), null, new Point(cx, topY - cupH * 0.06), cupW * 0.32, cupH * 0.13);
        // 可可粉点
        for (int i = 0; i < 5; i++)
        {
            double a = i * 1.257;
            double dx = Math.Cos(a) * cupW * 0.20;
            double dy = Math.Sin(a) * cupH * 0.07 - cupH * 0.06;
            dc.DrawEllipse(Br("#FF8A5A38"), null, new Point(cx + dx, topY + dy), Math.Max(0.9, width * 0.007), Math.Max(0.9, width * 0.007));
        }
    }

    private void DrawCoffeeMoka(DrawingContext dc, double width, double height)
    {
        double cx = width * 0.18;
        double baseY = height * 0.80;
        double mw = width * 0.16;
        double mh = height * 0.22;
        double topY = baseY - mh;
        Pen edge = Pn("#FF9AA3AB", 1.3);
        DrawSteam(dc, width, height, cx, topY + mh * 0.10, mw * 0.7, mh * 0.7);

        // 底座
        var baseGeo = new StreamGeometry();
        using (StreamGeometryContext ctx = baseGeo.Open())
        {
            ctx.BeginFigure(new Point(cx - mw * 0.42, baseY), true, true);
            ctx.LineTo(new Point(cx - mw * 0.50, baseY - mh * 0.34), true, false);
            ctx.LineTo(new Point(cx + mw * 0.50, baseY - mh * 0.34), true, false);
            ctx.LineTo(new Point(cx + mw * 0.42, baseY), true, false);
        }
        baseGeo.Freeze();
        dc.DrawGeometry(Br("#FFB9C2CA"), edge, baseGeo);
        // 上部壶身
        var topGeo = new StreamGeometry();
        using (StreamGeometryContext ctx = topGeo.Open())
        {
            ctx.BeginFigure(new Point(cx - mw * 0.32, topY + mh * 0.26), true, true);
            ctx.LineTo(new Point(cx - mw * 0.44, topY + mh * 0.52), true, false);
            ctx.LineTo(new Point(cx + mw * 0.44, topY + mh * 0.52), true, false);
            ctx.LineTo(new Point(cx + mw * 0.32, topY + mh * 0.26), true, false);
        }
        topGeo.Freeze();
        dc.DrawGeometry(Br("#FFC8D0D8"), edge, topGeo);
        // 壶盖与旋钮
        dc.DrawRoundedRectangle(Br("#FFB0BAC4"), edge, new Rect(cx - mw * 0.30, topY + mh * 0.18, mw * 0.60, mh * 0.10), 2, 2);
        dc.DrawRoundedRectangle(Br("#FF4A4F55"), null, new Rect(cx - mw * 0.10, topY + mh * 0.08, mw * 0.20, mh * 0.11), 2, 2);
        // 把手
        var handle = new StreamGeometry();
        using (StreamGeometryContext ctx = handle.Open())
        {
            ctx.BeginFigure(new Point(cx + mw * 0.34, topY + mh * 0.30), false, false);
            ctx.QuadraticBezierTo(new Point(cx + mw * 0.78, topY + mh * 0.30), new Point(cx + mw * 0.68, topY + mh * 0.50), true, false);
            ctx.QuadraticBezierTo(new Point(cx + mw * 0.62, topY + mh * 0.58), new Point(cx + mw * 0.42, topY + mh * 0.54), true, false);
        }
        handle.Freeze();
        dc.DrawGeometry(null, Pn("#FF4A4F55", Math.Max(2.4, width * 0.028)), handle);
        // 壶嘴
        var spout = new StreamGeometry();
        using (StreamGeometryContext ctx = spout.Open())
        {
            ctx.BeginFigure(new Point(cx - mw * 0.36, topY + mh * 0.34), false, false);
            ctx.LineTo(new Point(cx - mw * 0.60, topY + mh * 0.28), true, false);
            ctx.LineTo(new Point(cx - mw * 0.44, topY + mh * 0.46), true, false);
        }
        spout.Freeze();
        dc.DrawGeometry(Br("#FFC8D0D8"), edge, spout);
    }

    private void DrawCoffeeDrip(DrawingContext dc, double width, double height)
    {
        double cx = width * 0.18;
        double baseY = height * 0.80;
        double cupW = width * 0.17;
        double cupH = height * 0.13;
        double topY = baseY - cupH;
        Pen edge = Pn("#FFB08B6A", 1.4);
        DrawSteam(dc, width, height, cx, topY - cupH * 0.35, cupW, cupH * 0.9);

        // 杯身
        var body = new StreamGeometry();
        using (StreamGeometryContext ctx = body.Open())
        {
            ctx.BeginFigure(new Point(cx - cupW * 0.46, topY), true, true);
            ctx.LineTo(new Point(cx + cupW * 0.46, topY), true, false);
            ctx.LineTo(new Point(cx + cupW * 0.32, baseY), true, false);
            ctx.LineTo(new Point(cx - cupW * 0.32, baseY), true, false);
        }
        body.Freeze();
        dc.DrawGeometry(Br("#FFFFF9F0"), edge, body);
        // 挂耳滤袋
        var bag = new StreamGeometry();
        using (StreamGeometryContext ctx = bag.Open())
        {
            ctx.BeginFigure(new Point(cx - cupW * 0.34, topY - cupH * 0.36), true, true);
            ctx.LineTo(new Point(cx + cupW * 0.34, topY - cupH * 0.36), true, false);
            ctx.LineTo(new Point(cx + cupW * 0.28, topY + cupH * 0.02), true, false);
            ctx.LineTo(new Point(cx - cupW * 0.28, topY + cupH * 0.02), true, false);
        }
        bag.Freeze();
        dc.DrawGeometry(Br("#FFF7EBD4"), Pn("#FFC9A46A", 1.2), bag);
        // 咖啡粉
        dc.DrawEllipse(Br("#FF6B4226"), null, new Point(cx, topY - cupH * 0.34), cupW * 0.30, cupH * 0.05);
        // 挂耳纸架
        dc.DrawRoundedRectangle(Br("#FFFFFBF4"), edge, new Rect(cx - cupW * 0.40, topY - cupH * 0.40, cupW * 0.10, cupH * 0.16), 1.5, 1.5);
        dc.DrawRoundedRectangle(Br("#FFFFFBF4"), edge, new Rect(cx + cupW * 0.30, topY - cupH * 0.40, cupW * 0.10, cupH * 0.16), 1.5, 1.5);
        // 滴落的咖啡
        dc.DrawLine(Pn("#FF6B4226", Math.Max(1.4, width * 0.012)), new Point(cx, topY + cupH * 0.04), new Point(cx, topY + cupH * 0.14));
    }

    private void DrawWater(DrawingContext dc, double width, double height)
    {
        switch (_propVariant)
        {
            case 1: DrawWaterJar(dc, width, height); break;
            case 2: DrawWaterBottle(dc, width, height); break;
            case 3: DrawWaterSparkling(dc, width, height); break;
            case 4: DrawWaterCoconut(dc, width, height); break;
            case 5: DrawWaterSportBottle(dc, width, height); break;
            case 6: DrawWaterThermos(dc, width, height); break;
            case 7: DrawWaterJuice(dc, width, height); break;
            default: DrawWaterGlass(dc, width, height); break;
        }
    }

    private void DrawWaterBubbles(DrawingContext dc, double cx, double baseY, double gw, double gh)
    {
        for (int i = 0; i < 3; i++)
        {
            double phase = (_time * 0.45 + i * 0.31) % 1.0;
            double alpha = Math.Sin(Math.PI * phase) * 0.85;
            if (alpha <= 0.02) continue;
            double bx = cx + Math.Sin(_time * 1.8 + i * 2.1) * gw * 0.18;
            double by = baseY - gh * 0.10 - phase * gh * 0.45;
            double r = Math.Max(1.0, gw * (0.045 + i * 0.012));
            dc.PushOpacity(alpha);
            dc.DrawEllipse(Br("#E6FFFFFF"), null, new Point(bx, by), r, r);
            dc.Pop();
        }
    }

    private void DrawWaterGlass(DrawingContext dc, double width, double height)
    {
        double cx = width * 0.18;
        double baseY = height * 0.80;
        double glassW = width * 0.16;
        double glassH = height * 0.17;
        double topY = baseY - glassH;
        Pen edge = Pn("#FF9CC7DE", 1.4);

        // 水
        var water = new StreamGeometry();
        using (StreamGeometryContext ctx = water.Open())
        {
            double wy = topY + glassH * 0.30;
            ctx.BeginFigure(new Point(cx - glassW * 0.43, wy), true, true);
            ctx.QuadraticBezierTo(new Point(cx, wy - glassH * 0.05), new Point(cx + glassW * 0.43, wy), true, false);
            ctx.LineTo(new Point(cx + glassW * 0.34, baseY - glassH * 0.06), true, false);
            ctx.QuadraticBezierTo(new Point(cx, baseY), new Point(cx - glassW * 0.34, baseY - glassH * 0.06), true, false);
        }
        water.Freeze();
        dc.DrawGeometry(Br("#99BFE6FF"), null, water);
        DrawWaterBubbles(dc, cx, baseY, glassW, glassH);

        // 玻璃杯
        var glass = new StreamGeometry();
        using (StreamGeometryContext ctx = glass.Open())
        {
            ctx.BeginFigure(new Point(cx - glassW * 0.46, topY), true, true);
            ctx.LineTo(new Point(cx + glassW * 0.46, topY), true, false);
            ctx.LineTo(new Point(cx + glassW * 0.34, baseY - glassH * 0.06), true, false);
            ctx.QuadraticBezierTo(new Point(cx, baseY), new Point(cx - glassW * 0.34, baseY - glassH * 0.06), true, false);
        }
        glass.Freeze();
        dc.DrawGeometry(Br("#33FFFFFF"), edge, glass);
        dc.DrawEllipse(null, edge, new Point(cx, topY), glassW * 0.46, glassH * 0.075);
        dc.DrawLine(Pn("#99FFFFFF", Math.Max(1.2, width * 0.014)),
            new Point(cx - glassW * 0.30, topY + glassH * 0.14),
            new Point(cx - glassW * 0.24, baseY - glassH * 0.18));

        // 柠檬片
        double lx = cx + glassW * 0.40;
        double ly = topY - glassH * 0.02;
        double lr = Math.Max(3.0, glassW * 0.22);
        dc.DrawEllipse(Br("#FFFFE066"), Pn("#FFE0B43C", 1.1), new Point(lx, ly), lr, lr);
        dc.DrawEllipse(Br("#FFFFF3B8"), null, new Point(lx, ly), lr * 0.72, lr * 0.72);
        dc.DrawLine(Pn("#FFE0B43C", 0.9), new Point(lx - lr * 0.65, ly), new Point(lx + lr * 0.65, ly));
        dc.DrawLine(Pn("#FFE0B43C", 0.9), new Point(lx, ly - lr * 0.65), new Point(lx, ly + lr * 0.65));
    }

    private void DrawWaterJar(DrawingContext dc, double width, double height)
    {
        double cx = width * 0.18;
        double baseY = height * 0.80;
        double jarW = width * 0.16;
        double jarH = height * 0.20;
        double topY = baseY - jarH;
        Pen edge = Pn("#FF9CC7DE", 1.4);

        // 水
        var water = new StreamGeometry();
        using (StreamGeometryContext ctx = water.Open())
        {
            double wy = topY + jarH * 0.28;
            ctx.BeginFigure(new Point(cx - jarW * 0.42, wy), true, true);
            ctx.QuadraticBezierTo(new Point(cx, wy - jarH * 0.045), new Point(cx + jarW * 0.42, wy), true, false);
            ctx.LineTo(new Point(cx + jarW * 0.42, baseY - jarH * 0.14), true, false);
            ctx.QuadraticBezierTo(new Point(cx, baseY - jarH * 0.04), new Point(cx - jarW * 0.42, baseY - jarH * 0.14), true, false);
        }
        water.Freeze();
        dc.DrawGeometry(Br("#99BFE6FF"), null, water);
        DrawWaterBubbles(dc, cx, baseY, jarW, jarH);

        // 梅森罐
        dc.DrawRoundedRectangle(Br("#40FFFFFF"), edge, new Rect(cx - jarW * 0.48, topY, jarW * 0.96, jarH), jarW * 0.16, jarW * 0.16);
        dc.DrawRoundedRectangle(Br("#FFE8DCCB"), Pn("#FFBFAE96", 1.2), new Rect(cx - jarW * 0.42, topY - jarH * 0.10, jarW * 0.84, jarH * 0.10), 2, 2);
        // 吸管
        dc.DrawLine(Pn("#FFFF8FA3", Math.Max(2.2, width * 0.022)), new Point(cx + jarW * 0.16, topY + jarH * 0.10), new Point(cx + jarW * 0.42, topY - jarH * 0.30));
        // 薄荷叶
        for (int i = 0; i < 2; i++)
        {
            double mx = cx - jarW * (0.16 + i * 0.14);
            double my = topY - jarH * 0.02 - i * jarH * 0.03;
            dc.PushTransform(new RotateTransform(-25 - i * 35, mx, my));
            dc.DrawEllipse(Br("#FF7BC47F"), Pn("#FF4E9460", 1.0), new Point(mx, my), jarW * 0.15, jarH * 0.055);
            dc.Pop();
        }
        // 高光
        dc.DrawLine(Pn("#99FFFFFF", Math.Max(1.1, width * 0.013)),
            new Point(cx - jarW * 0.34, topY + jarH * 0.18),
            new Point(cx - jarW * 0.34, baseY - jarH * 0.22));
    }

    private void DrawWaterBottle(DrawingContext dc, double width, double height)
    {
        double cx = width * 0.18;
        double baseY = height * 0.80;
        double bw = width * 0.13;
        double bh = height * 0.24;
        double topY = baseY - bh;
        Pen edge = Pn("#FF8FB8D0", 1.4);

        // 瓶身
        var bottle = new StreamGeometry();
        using (StreamGeometryContext ctx = bottle.Open())
        {
            ctx.BeginFigure(new Point(cx - bw * 0.32, topY + bh * 0.22), true, true);
            ctx.LineTo(new Point(cx - bw * 0.50, topY + bh * 0.38), true, false);
            ctx.LineTo(new Point(cx - bw * 0.50, baseY - bh * 0.08), true, false);
            ctx.QuadraticBezierTo(new Point(cx, baseY), new Point(cx + bw * 0.50, baseY - bh * 0.08), true, false);
            ctx.LineTo(new Point(cx + bw * 0.50, topY + bh * 0.38), true, false);
            ctx.LineTo(new Point(cx + bw * 0.32, topY + bh * 0.22), true, false);
        }
        bottle.Freeze();
        dc.DrawGeometry(Br("#66EAF6FF"), edge, bottle);

        // 水
        var water = new StreamGeometry();
        using (StreamGeometryContext ctx = water.Open())
        {
            double wy = topY + bh * 0.40;
            ctx.BeginFigure(new Point(cx - bw * 0.46, wy), true, true);
            ctx.QuadraticBezierTo(new Point(cx, wy - bh * 0.035), new Point(cx + bw * 0.46, wy), true, false);
            ctx.LineTo(new Point(cx + bw * 0.46, baseY - bh * 0.10), true, false);
            ctx.QuadraticBezierTo(new Point(cx, baseY - bh * 0.03), new Point(cx - bw * 0.46, baseY - bh * 0.10), true, false);
        }
        water.Freeze();
        dc.DrawGeometry(Br("#99A9DDFF"), null, water);

        // 瓶盖
        dc.DrawRoundedRectangle(Br("#FF4F9BD9"), Pn("#FF2F6FA8", 1.0), new Rect(cx - bw * 0.30, topY, bw * 0.60, bh * 0.18), 2.5, 2.5);
        // 标签
        dc.DrawRoundedRectangle(Br("#FFEAF7FF"), Pn("#FF9CC7DE", 1.0), new Rect(cx - bw * 0.46, topY + bh * 0.52, bw * 0.92, bh * 0.22), 2, 2);
        dc.DrawEllipse(Br("#FF6FC1F0"), null, new Point(cx, topY + bh * 0.63), bw * 0.16, bw * 0.16);
        // 高光
        dc.DrawLine(Pn("#CCFFFFFF", Math.Max(1.1, width * 0.012)),
            new Point(cx - bw * 0.32, topY + bh * 0.42),
            new Point(cx - bw * 0.32, baseY - bh * 0.16));
    }

    private void DrawWaterSparkling(DrawingContext dc, double width, double height)
    {
        double cx = width * 0.18;
        double baseY = height * 0.80;
        double gw = width * 0.15;
        double gh = height * 0.22;
        double topY = baseY - gh;
        Pen edge = Pn("#FF9CC7DE", 1.4);

        // 水
        var water = new StreamGeometry();
        using (StreamGeometryContext ctx = water.Open())
        {
            double wy = topY + gh * 0.18;
            ctx.BeginFigure(new Point(cx - gw * 0.43, wy), true, true);
            ctx.QuadraticBezierTo(new Point(cx, wy - gh * 0.04), new Point(cx + gw * 0.43, wy), true, false);
            ctx.LineTo(new Point(cx + gw * 0.33, baseY - gh * 0.05), true, false);
            ctx.QuadraticBezierTo(new Point(cx, baseY), new Point(cx - gw * 0.33, baseY - gh * 0.05), true, false);
        }
        water.Freeze();
        dc.DrawGeometry(Br("#8CB8E6FF"), null, water);

        // 冰块
        for (int i = 0; i < 3; i++)
        {
            double ix = cx + gw * (i == 1 ? 0.08 : -0.18 + i * 0.02);
            double iy = topY + gh * (0.30 + i * 0.14);
            dc.PushTransform(new RotateTransform(-12 + i * 14, ix, iy));
            dc.DrawRoundedRectangle(Br("#B3EAF7FF"), Pn("#CCFFFFFF", 1.0), new Rect(ix - gw * 0.11, iy - gw * 0.09, gw * 0.22, gw * 0.18), 2, 2);
            dc.Pop();
        }
        DrawWaterBubbles(dc, cx, baseY, gw, gh);

        // 杯身
        var glass = new StreamGeometry();
        using (StreamGeometryContext ctx = glass.Open())
        {
            ctx.BeginFigure(new Point(cx - gw * 0.46, topY), true, true);
            ctx.LineTo(new Point(cx + gw * 0.46, topY), true, false);
            ctx.LineTo(new Point(cx + gw * 0.33, baseY - gh * 0.05), true, false);
            ctx.QuadraticBezierTo(new Point(cx, baseY), new Point(cx - gw * 0.33, baseY - gh * 0.05), true, false);
        }
        glass.Freeze();
        dc.DrawGeometry(Br("#1AFFFFFF"), edge, glass);
        dc.DrawEllipse(null, edge, new Point(cx, topY), gw * 0.46, gh * 0.065);
        dc.DrawLine(Pn("#99FFFFFF", Math.Max(1.2, width * 0.014)),
            new Point(cx - gw * 0.30, topY + gh * 0.16),
            new Point(cx - gw * 0.24, baseY - gh * 0.18));

        // 青柠角
        double lx = cx + gw * 0.36;
        double ly = topY - gh * 0.01;
        dc.PushTransform(new RotateTransform(20, lx, ly));
        var wedge = new StreamGeometry();
        using (StreamGeometryContext ctx = wedge.Open())
        {
            ctx.BeginFigure(new Point(lx, ly), true, true);
            ctx.ArcTo(new Point(lx, ly + gh * 0.20), new Size(gw * 0.26, gw * 0.26), 0, false, SweepDirection.Clockwise, true, false);
        }
        wedge.Freeze();
        dc.DrawGeometry(Br("#FF9BDB7A"), Pn("#FF5FA84A", 1.0), wedge);
        dc.Pop();
    }

    private void DrawWaterCoconut(DrawingContext dc, double width, double height)
    {
        double cx = width * 0.18;
        double baseY = height * 0.80;
        double r = width * 0.115;
        double topY = baseY - r * 1.9;
        Pen edge = Pn("#FF8D6A44", 1.3);

        // 椰壳
        dc.DrawEllipse(Br("#FF9A6E45"), edge, new Point(cx, baseY - r * 0.95), r, r * 1.05);
        // 白色椰肉顶部
        dc.DrawEllipse(Br("#FFFFFBF2"), Pn("#FFD8C3A8", 1.1), new Point(cx, topY + r * 0.22), r * 0.86, r * 0.28);
        dc.DrawEllipse(Br("#FFEAF6FF"), null, new Point(cx, topY + r * 0.24), r * 0.62, r * 0.18);
        // 吸管
        dc.DrawLine(Pn("#FFFF8FA3", Math.Max(2.2, width * 0.022)), new Point(cx + r * 0.18, topY + r * 0.24), new Point(cx + r * 0.46, topY - r * 0.72));
        // 小纸伞
        dc.DrawLine(Pn("#FFB98A52", 1.3), new Point(cx - r * 0.30, topY + r * 0.22), new Point(cx - r * 0.52, topY - r * 0.56));
        var umbrella = new StreamGeometry();
        using (StreamGeometryContext ctx = umbrella.Open())
        {
            ctx.BeginFigure(new Point(cx - r * 0.90, topY - r * 0.42), true, true);
            ctx.QuadraticBezierTo(new Point(cx - r * 0.52, topY - r * 0.98), new Point(cx - r * 0.14, topY - r * 0.42), true, false);
        }
        umbrella.Freeze();
        dc.DrawGeometry(Br("#FF7BC4E8"), Pn("#FF4E94B8", 1.0), umbrella);
        // 高光
        dc.DrawEllipse(Br("#33FFFFFF"), null, new Point(cx - r * 0.36, baseY - r * 1.20), r * 0.16, r * 0.36);
    }

    private void DrawWaterSportBottle(DrawingContext dc, double width, double height)
    {
        double cx = width * 0.18;
        double baseY = height * 0.80;
        double bw = width * 0.15;
        double bh = height * 0.25;
        double topY = baseY - bh;
        Pen edge = Pn("#FF4F8A6A", 1.3);

        // 瓶身
        dc.DrawRoundedRectangle(Br("#FF6FC49A"), edge, new Rect(cx - bw * 0.46, topY + bh * 0.16, bw * 0.92, bh * 0.84), bw * 0.18, bw * 0.18);
        // 水窗刻度
        dc.DrawRoundedRectangle(Br("#CCEAFBF1"), null, new Rect(cx - bw * 0.22, topY + bh * 0.28, bw * 0.44, bh * 0.56), bw * 0.10, bw * 0.10);
        for (int i = 0; i < 3; i++)
            dc.DrawLine(Pn("#FF6FA98A", 1.0), new Point(cx - bw * 0.12, topY + bh * (0.38 + i * 0.14)), new Point(cx + bw * 0.12, topY + bh * (0.38 + i * 0.14)));
        // 瓶盖
        dc.DrawRoundedRectangle(Br("#FF3E8A66"), edge, new Rect(cx - bw * 0.34, topY + bh * 0.04, bw * 0.68, bh * 0.14), 3, 3);
        // 提环
        var loop = new StreamGeometry();
        using (StreamGeometryContext ctx = loop.Open())
        {
            ctx.BeginFigure(new Point(cx - bw * 0.26, topY + bh * 0.06), false, false);
            ctx.QuadraticBezierTo(new Point(cx - bw * 0.60, topY - bh * 0.10), new Point(cx - bw * 0.34, topY - bh * 0.14), true, false);
            ctx.QuadraticBezierTo(new Point(cx - bw * 0.10, topY - bh * 0.10), new Point(cx - bw * 0.10, topY + bh * 0.05), true, false);
        }
        loop.Freeze();
        dc.DrawGeometry(null, Pn("#FF3E8A66", Math.Max(2.2, width * 0.024)), loop);
        // 高光
        dc.DrawLine(Pn("#99FFFFFF", Math.Max(1.1, width * 0.013)), new Point(cx - bw * 0.36, topY + bh * 0.28), new Point(cx - bw * 0.36, baseY - bh * 0.20));
    }

    private void DrawWaterThermos(DrawingContext dc, double width, double height)
    {
        double cx = width * 0.18;
        double baseY = height * 0.80;
        double bw = width * 0.14;
        double bh = height * 0.25;
        double topY = baseY - bh;
        Pen edge = Pn("#FF8A97A6", 1.3);

        // 不锈钢杯身
        var body = new LinearGradientBrush(
            (Color)ColorConverter.ConvertFromString("#FFE9EEF3"),
            (Color)ColorConverter.ConvertFromString("#FFB9C4CF"), 0);
        body.Freeze();
        dc.DrawRoundedRectangle(body, edge, new Rect(cx - bw * 0.46, topY + bh * 0.20, bw * 0.92, bh * 0.80), bw * 0.14, bw * 0.14);
        // 杯盖
        dc.DrawRoundedRectangle(Br("#FF4F6B7A"), edge, new Rect(cx - bw * 0.40, topY + bh * 0.06, bw * 0.80, bh * 0.16), 3, 3);
        dc.DrawRoundedRectangle(Br("#FF6F8B9A"), null, new Rect(cx - bw * 0.22, topY, bw * 0.44, bh * 0.08), 2, 2);
        // 装饰条
        dc.DrawRoundedRectangle(Br("#FF4F6B7A"), null, new Rect(cx - bw * 0.46, topY + bh * 0.52, bw * 0.92, bh * 0.10), 0, 0);
        // 高光
        dc.DrawLine(Pn("#CCFFFFFF", Math.Max(1.2, width * 0.013)), new Point(cx - bw * 0.30, topY + bh * 0.30), new Point(cx - bw * 0.30, baseY - bh * 0.14));
    }

    private void DrawWaterJuice(DrawingContext dc, double width, double height)
    {
        double cx = width * 0.18;
        double baseY = height * 0.80;
        double gw = width * 0.15;
        double gh = height * 0.21;
        double topY = baseY - gh;
        Pen edge = Pn("#FFD8B77A", 1.3);

        // 橙汁
        var juice = new StreamGeometry();
        using (StreamGeometryContext ctx = juice.Open())
        {
            double wy = topY + gh * 0.20;
            ctx.BeginFigure(new Point(cx - gw * 0.43, wy), true, true);
            ctx.QuadraticBezierTo(new Point(cx, wy - gh * 0.04), new Point(cx + gw * 0.43, wy), true, false);
            ctx.LineTo(new Point(cx + gw * 0.33, baseY - gh * 0.05), true, false);
            ctx.QuadraticBezierTo(new Point(cx, baseY), new Point(cx - gw * 0.33, baseY - gh * 0.05), true, false);
        }
        juice.Freeze();
        dc.DrawGeometry(Br("#FFFFB347"), null, juice);
        // 吸管
        dc.DrawLine(Pn("#FFFF7BA6", Math.Max(2.2, width * 0.022)), new Point(cx + gw * 0.16, topY + gh * 0.20), new Point(cx + gw * 0.42, topY - gh * 0.24));

        // 杯身
        var glass = new StreamGeometry();
        using (StreamGeometryContext ctx = glass.Open())
        {
            ctx.BeginFigure(new Point(cx - gw * 0.46, topY), true, true);
            ctx.LineTo(new Point(cx + gw * 0.46, topY), true, false);
            ctx.LineTo(new Point(cx + gw * 0.33, baseY - gh * 0.05), true, false);
            ctx.QuadraticBezierTo(new Point(cx, baseY), new Point(cx - gw * 0.33, baseY - gh * 0.05), true, false);
        }
        glass.Freeze();
        dc.DrawGeometry(Br("#1AFFFFFF"), edge, glass);
        dc.DrawEllipse(null, edge, new Point(cx, topY), gw * 0.46, gh * 0.065);
        dc.DrawLine(Pn("#99FFFFFF", Math.Max(1.2, width * 0.013)),
            new Point(cx - gw * 0.30, topY + gh * 0.16),
            new Point(cx - gw * 0.24, baseY - gh * 0.18));

        // 橙片
        double lx = cx - gw * 0.40;
        double ly = topY - gh * 0.02;
        double lr = Math.Max(3.2, gw * 0.24);
        dc.DrawEllipse(Br("#FFFF9F3C"), Pn("#FFD97B2A", 1.1), new Point(lx, ly), lr, lr);
        dc.DrawEllipse(Br("#FFFFD48A"), null, new Point(lx, ly), lr * 0.74, lr * 0.74);
        for (int i = 0; i < 4; i++)
        {
            double a = i * Math.PI / 4.0;
            dc.DrawLine(Pn("#FFFFF3D0", 0.9),
                new Point(lx - Math.Cos(a) * lr * 0.68, ly - Math.Sin(a) * lr * 0.68),
                new Point(lx + Math.Cos(a) * lr * 0.68, ly + Math.Sin(a) * lr * 0.68));
        }
    }

    private void DrawLantern(DrawingContext dc, double width, double height)
    {
        switch (_propVariant)
        {
            case 1: DrawLanternPaper(dc, width, height); break;
            case 2: DrawLanternKerosene(dc, width, height); break;
            case 3: DrawLanternMoon(dc, width, height); break;
            case 4: DrawLanternPumpkin(dc, width, height); break;
            case 5: DrawLanternBunny(dc, width, height); break;
            case 6: DrawLanternFairyJar(dc, width, height); break;
            case 7: DrawLanternMushroom(dc, width, height); break;
            default: DrawLanternRed(dc, width, height); break;
        }
    }

    private static void DrawLanternGlow(DrawingContext dc, double cx, double cy, double rx, double ry)
    {
        var glow = new RadialGradientBrush
        {
            Center = new Point(0.5, 0.5),
            GradientOrigin = new Point(0.5, 0.5),
            RadiusX = 0.5,
            RadiusY = 0.5,
        };
        glow.GradientStops.Add(new GradientStop((Color)ColorConverter.ConvertFromString("#66FFB74D"), 0));
        glow.GradientStops.Add(new GradientStop((Color)ColorConverter.ConvertFromString("#00FFB74D"), 1));
        glow.Freeze();
        dc.DrawEllipse(glow, null, new Point(cx, cy), rx, ry);
    }

    private void DrawLanternRed(DrawingContext dc, double width, double height)
    {
        double cx = width * 0.16;
        double cy = height * 0.62;
        double lw = width * 0.16;
        double lh = height * 0.20;
        DrawLanternGlow(dc, cx, cy, lw * 2.2, lh * 1.6);

        dc.DrawLine(Pn("#FF8D6E4F", 1.4), new Point(cx, height * 0.30), new Point(cx, cy - lh * 0.55));

        var body = new LinearGradientBrush(
            (Color)ColorConverter.ConvertFromString("#FFFFB25C"),
            (Color)ColorConverter.ConvertFromString("#FFE25A2B"), 90);
        body.Freeze();
        Pen edge = Pn("#FF9A3B1F", 1.0);
        dc.DrawRoundedRectangle(body, edge, new Rect(cx - lw / 2, cy - lh * 0.45, lw, lh * 0.9), lw * 0.42, lw * 0.42);

        Pen rib = Pn("#55FFF1D6", 1.0);
        dc.DrawLine(rib, new Point(cx - lw * 0.18, cy - lh * 0.4), new Point(cx - lw * 0.18, cy + lh * 0.4));
        dc.DrawLine(rib, new Point(cx + lw * 0.18, cy - lh * 0.4), new Point(cx + lw * 0.18, cy + lh * 0.4));

        Brush cap = Br("#FF6B4A2E");
        dc.DrawRoundedRectangle(cap, null, new Rect(cx - lw * 0.32, cy - lh * 0.56, lw * 0.64, lh * 0.14), 1.5, 1.5);
        dc.DrawRoundedRectangle(cap, null, new Rect(cx - lw * 0.30, cy + lh * 0.42, lw * 0.60, lh * 0.14), 1.5, 1.5);
        dc.DrawLine(Pn("#FFD97B3A", 1.3), new Point(cx, cy + lh * 0.56), new Point(cx, cy + lh * 0.78));
    }

    private void DrawLanternPaper(DrawingContext dc, double width, double height)
    {
        double cx = width * 0.16;
        double cy = height * 0.60;
        double lw = width * 0.17;
        double lh = height * 0.24;
        DrawLanternGlow(dc, cx, cy, lw * 2.1, lh * 1.5);
        dc.DrawLine(Pn("#FF8D6E4F", 1.3), new Point(cx, height * 0.24), new Point(cx, cy - lh * 0.5));

        var body = new LinearGradientBrush(
            (Color)ColorConverter.ConvertFromString("#FFFFF3D6"),
            (Color)ColorConverter.ConvertFromString("#FFF3C98E"), 90);
        body.Freeze();
        Pen edge = Pn("#FFB98A52", 1.2);
        dc.DrawRoundedRectangle(body, edge, new Rect(cx - lw * 0.5, cy - lh * 0.5, lw, lh), lw * 0.46, lw * 0.46);

        // 竹骨横纹
        Pen rib = Pn("#66B98A52", 1.0);
        for (int i = -2; i <= 2; i++)
        {
            double y = cy + i * lh * 0.14;
            dc.DrawLine(rib, new Point(cx - lw * 0.42, y), new Point(cx + lw * 0.42, y));
        }
        // 红色波浪纹
        Pen wave = Pn("#B3D9534F", 1.6);
        dc.DrawGeometry(null, wave, ArcGeometry(new Point(cx - lw * 0.32, cy + lh * 0.20), new Point(cx - lw * 0.12, cy + lh * 0.12), new Point(cx, cy + lh * 0.20)));
        dc.DrawGeometry(null, wave, ArcGeometry(new Point(cx, cy + lh * 0.20), new Point(cx + lw * 0.16, cy + lh * 0.12), new Point(cx + lw * 0.32, cy + lh * 0.20)));

        // 上下木盖
        Brush cap = Br("#FF6B4A2E");
        dc.DrawRoundedRectangle(cap, null, new Rect(cx - lw * 0.30, cy - lh * 0.58, lw * 0.60, lh * 0.12), 1.5, 1.5);
        dc.DrawRoundedRectangle(cap, null, new Rect(cx - lw * 0.26, cy + lh * 0.46, lw * 0.52, lh * 0.12), 1.5, 1.5);
        dc.DrawLine(Pn("#FFD97B3A", 1.3), new Point(cx, cy + lh * 0.58), new Point(cx, cy + lh * 0.76));
    }

    private void DrawLanternKerosene(DrawingContext dc, double width, double height)
    {
        double cx = width * 0.17;
        double baseY = height * 0.80;
        double lw = width * 0.17;
        double lh = height * 0.26;
        double topY = baseY - lh;
        DrawLanternGlow(dc, cx, baseY - lh * 0.48, lw * 2.0, lh * 1.4);
        Pen brass = Pn("#FF9A733E", 1.2);
        Brush brassFill = Br("#FFD6A45C");

        // 提手
        var handle = new StreamGeometry();
        using (StreamGeometryContext ctx = handle.Open())
        {
            ctx.BeginFigure(new Point(cx - lw * 0.30, topY + lh * 0.18), false, false);
            ctx.QuadraticBezierTo(new Point(cx, topY - lh * 0.22), new Point(cx + lw * 0.30, topY + lh * 0.18), true, false);
        }
        handle.Freeze();
        dc.DrawGeometry(null, Pn("#FF8D6E4F", 1.6), handle);

        // 玻璃罩
        var glass = new StreamGeometry();
        using (StreamGeometryContext ctx = glass.Open())
        {
            ctx.BeginFigure(new Point(cx - lw * 0.28, topY + lh * 0.16), true, true);
            ctx.QuadraticBezierTo(new Point(cx - lw * 0.40, topY + lh * 0.40), new Point(cx - lw * 0.26, topY + lh * 0.58), true, false);
            ctx.LineTo(new Point(cx + lw * 0.26, topY + lh * 0.58), true, false);
            ctx.QuadraticBezierTo(new Point(cx + lw * 0.40, topY + lh * 0.40), new Point(cx + lw * 0.28, topY + lh * 0.16), true, false);
        }
        glass.Freeze();
        dc.DrawGeometry(Br("#33FFF3D0"), Pn("#FFC9A46A", 1.2), glass);

        // 火苗
        double flicker = 1.0 + Math.Sin(_time * 9.0) * 0.12;
        var flame = new StreamGeometry();
        using (StreamGeometryContext ctx = flame.Open())
        {
            double fy = topY + lh * 0.56;
            ctx.BeginFigure(new Point(cx, fy), true, true);
            ctx.QuadraticBezierTo(new Point(cx - lw * 0.14, fy - lh * 0.12 * flicker), new Point(cx, fy - lh * 0.26 * flicker), true, false);
            ctx.QuadraticBezierTo(new Point(cx + lw * 0.14, fy - lh * 0.12 * flicker), new Point(cx, fy), true, false);
        }
        flame.Freeze();
        dc.DrawGeometry(Br("#FFFFD45C"), null, flame);
        dc.DrawEllipse(Br("#FFFFF3B0"), null, new Point(cx, topY + lh * 0.50), lw * 0.07, lh * 0.07);

        // 灯座
        dc.DrawRoundedRectangle(brassFill, brass, new Rect(cx - lw * 0.34, topY + lh * 0.56, lw * 0.68, lh * 0.14), 3, 3);
        var baseGeo = new StreamGeometry();
        using (StreamGeometryContext ctx = baseGeo.Open())
        {
            ctx.BeginFigure(new Point(cx - lw * 0.40, topY + lh * 0.70), true, true);
            ctx.LineTo(new Point(cx + lw * 0.40, topY + lh * 0.70), true, false);
            ctx.LineTo(new Point(cx + lw * 0.52, baseY), true, false);
            ctx.LineTo(new Point(cx - lw * 0.52, baseY), true, false);
        }
        baseGeo.Freeze();
        dc.DrawGeometry(brassFill, brass, baseGeo);
    }

    private void DrawLanternMoon(DrawingContext dc, double width, double height)
    {
        double cx = width * 0.17;
        double cy = height * 0.62;
        double r = width * 0.14;
        DrawLanternGlow(dc, cx, cy, r * 2.2, r * 2.0);

        // 木底座
        dc.DrawRoundedRectangle(Br("#FFB98A5E"), Pn("#FF8D6A44", 1.2), new Rect(cx - r * 0.62, cy + r * 0.78, r * 1.24, r * 0.26), 3, 3);
        dc.DrawLine(Pn("#FF8D6A44", 1.2), new Point(cx - r * 0.30, cy + r * 0.78), new Point(cx - r * 0.30, cy + r * 0.68));
        dc.DrawLine(Pn("#FF8D6A44", 1.2), new Point(cx + r * 0.30, cy + r * 0.78), new Point(cx + r * 0.30, cy + r * 0.68));

        // 月亮球体
        var moon = new RadialGradientBrush
        {
            Center = new Point(0.38, 0.34),
            GradientOrigin = new Point(0.38, 0.34),
            RadiusX = 0.7,
            RadiusY = 0.7,
        };
        moon.GradientStops.Add(new GradientStop((Color)ColorConverter.ConvertFromString("#FFFFFBE0"), 0));
        moon.GradientStops.Add(new GradientStop((Color)ColorConverter.ConvertFromString("#FFFFE08A"), 0.65));
        moon.GradientStops.Add(new GradientStop((Color)ColorConverter.ConvertFromString("#FFF2B95C"), 1));
        moon.Freeze();
        dc.DrawEllipse(moon, Pn("#FFE0B45C", 1.2), new Point(cx, cy), r, r);

        // 小星星与月牙纹
        DrawSparkle(dc, cx - r * 0.34, cy - r * 0.28, r * 0.18, Br("#FFFFF8D8"), 0.95);
        DrawSparkle(dc, cx + r * 0.36, cy + r * 0.10, r * 0.14, Br("#FFFFF8D8"), 0.85);
        dc.DrawEllipse(Br("#FFF6C96A"), null, new Point(cx + r * 0.10, cy - r * 0.26), r * 0.20, r * 0.20);
        dc.DrawEllipse(moon, null, new Point(cx + r * 0.20, cy - r * 0.32), r * 0.17, r * 0.17);
    }

    private void DrawLanternPumpkin(DrawingContext dc, double width, double height)
    {
        double cx = width * 0.17;
        double cy = height * 0.65;
        double pw = width * 0.16;
        double ph = height * 0.15;
        DrawLanternGlow(dc, cx, cy, pw * 2.1, ph * 1.8);
        Pen edge = Pn("#FFB85C1E", 1.3);

        // 南瓜瓣
        dc.DrawEllipse(Br("#FFF28A2E"), edge, new Point(cx - pw * 0.42, cy), pw * 0.58, ph);
        dc.DrawEllipse(Br("#FFF28A2E"), edge, new Point(cx + pw * 0.42, cy), pw * 0.58, ph);
        dc.DrawEllipse(Br("#FFF79A3C"), edge, new Point(cx, cy), pw * 0.72, ph * 1.02);
        // 瓜蒂与叶子
        dc.DrawRoundedRectangle(Br("#FF6E8A3A"), Pn("#FF4E6A2A", 1.0), new Rect(cx - pw * 0.10, cy - ph * 1.18, pw * 0.20, ph * 0.26), 2, 2);
        dc.PushTransform(new RotateTransform(-28, cx + pw * 0.28, cy - ph * 1.05));
        dc.DrawEllipse(Br("#FF7BC47F"), Pn("#FF4E9460", 1.0), new Point(cx + pw * 0.28, cy - ph * 1.05), pw * 0.26, ph * 0.12);
        dc.Pop();
        // 发光笑脸
        Brush glow = Br("#FFFFE27A");
        var eyeL = new StreamGeometry();
        using (StreamGeometryContext ctx = eyeL.Open())
        {
            ctx.BeginFigure(new Point(cx - pw * 0.36, cy - ph * 0.10), true, true);
            ctx.LineTo(new Point(cx - pw * 0.12, cy - ph * 0.30), true, false);
            ctx.LineTo(new Point(cx - pw * 0.14, cy + ph * 0.06), true, false);
        }
        eyeL.Freeze();
        dc.DrawGeometry(glow, null, eyeL);
        var eyeR = new StreamGeometry();
        using (StreamGeometryContext ctx = eyeR.Open())
        {
            ctx.BeginFigure(new Point(cx + pw * 0.36, cy - ph * 0.10), true, true);
            ctx.LineTo(new Point(cx + pw * 0.12, cy - ph * 0.30), true, false);
            ctx.LineTo(new Point(cx + pw * 0.14, cy + ph * 0.06), true, false);
        }
        eyeR.Freeze();
        dc.DrawGeometry(glow, null, eyeR);
        dc.DrawGeometry(null, Pn("#FFFFE27A", Math.Max(1.6, width * 0.018)), ArcGeometry(new Point(cx - pw * 0.34, cy + ph * 0.24), new Point(cx, cy + ph * 0.62), new Point(cx + pw * 0.34, cy + ph * 0.24)));
    }

    private void DrawLanternBunny(DrawingContext dc, double width, double height)
    {
        double cx = width * 0.17;
        double cy = height * 0.64;
        double r = width * 0.115;
        DrawLanternGlow(dc, cx, cy, r * 2.3, r * 2.0);
        Pen edge = Pn("#FFD8A8B8", 1.3);

        // 提杆
        dc.DrawLine(Pn("#FFB98A52", 1.5), new Point(cx - r * 1.15, cy - r * 1.30), new Point(cx - r * 0.20, cy - r * 0.72));
        dc.DrawLine(Pn("#FFB98A52", 1.3), new Point(cx, cy - r * 0.92), new Point(cx, cy - r * 1.55));
        // 耳朵
        for (int i = -1; i <= 1; i += 2)
        {
            dc.PushTransform(new RotateTransform(i * 14, cx + i * r * 0.34, cy - r * 0.80));
            dc.DrawEllipse(Br("#FFFFFBF5"), edge, new Point(cx + i * r * 0.34, cy - r * 1.15), r * 0.20, r * 0.52);
            dc.DrawEllipse(Br("#FFF7BECB"), null, new Point(cx + i * r * 0.34, cy - r * 1.12), r * 0.09, r * 0.34);
            dc.Pop();
        }
        // 身体与头
        dc.DrawEllipse(Br("#FFFFFBF5"), edge, new Point(cx, cy + r * 0.55), r * 0.72, r * 0.62);
        dc.DrawEllipse(Br("#FFFFFBF5"), edge, new Point(cx, cy), r * 0.82, r * 0.76);
        // 腮红与五官
        dc.DrawEllipse(Br("#99FF9FB0"), null, new Point(cx - r * 0.48, cy + r * 0.10), r * 0.15, r * 0.09);
        dc.DrawEllipse(Br("#99FF9FB0"), null, new Point(cx + r * 0.48, cy + r * 0.10), r * 0.15, r * 0.09);
        dc.DrawEllipse(Br("#FF5A4034"), null, new Point(cx - r * 0.30, cy - r * 0.06), r * 0.08, r * 0.10);
        dc.DrawEllipse(Br("#FF5A4034"), null, new Point(cx + r * 0.30, cy - r * 0.06), r * 0.08, r * 0.10);
        dc.DrawEllipse(Br("#FFF29AA8"), null, new Point(cx, cy + r * 0.14), r * 0.07, r * 0.05);
        // 小尾巴
        dc.DrawEllipse(Br("#FFFFFBF5"), edge, new Point(cx + r * 0.74, cy + r * 0.70), r * 0.18, r * 0.18);
    }

    private void DrawLanternFairyJar(DrawingContext dc, double width, double height)
    {
        double cx = width * 0.17;
        double baseY = height * 0.80;
        double jw = width * 0.16;
        double jh = height * 0.23;
        double topY = baseY - jh;
        DrawLanternGlow(dc, cx, baseY - jh * 0.50, jw * 2.0, jh * 1.3);
        Pen edge = Pn("#FFB9C9D4", 1.3);

        // 玻璃罐
        dc.DrawRoundedRectangle(Br("#26FFF8E0"), edge, new Rect(cx - jw * 0.46, topY + jh * 0.12, jw * 0.92, jh * 0.88), jw * 0.16, jw * 0.16);
        // 软木塞
        dc.DrawRoundedRectangle(Br("#FFC9A46A"), Pn("#FF9A7644", 1.1), new Rect(cx - jw * 0.26, topY, jw * 0.52, jh * 0.16), 2, 2);
        // 星星灯串
        double[] xs = { -0.24, 0.10, -0.08, 0.24, -0.20, 0.16 };
        double[] ys = { 0.28, 0.36, 0.50, 0.58, 0.68, 0.78 };
        for (int i = 0; i < xs.Length; i++)
        {
            double twinkle = 0.55 + 0.45 * Math.Sin(_time * 2.4 + i * 1.3);
            double fx = cx + xs[i] * jw;
            double fy = topY + ys[i] * jh;
            dc.PushOpacity(Math.Clamp(twinkle, 0.2, 1));
            dc.DrawEllipse(Br("#66FFE27A"), null, new Point(fx, fy), jw * 0.16, jw * 0.16);
            dc.DrawEllipse(Br("#FFFFE27A"), null, new Point(fx, fy), Math.Max(1.2, jw * 0.05), Math.Max(1.2, jw * 0.05));
            dc.Pop();
        }
        // 高光
        dc.DrawLine(Pn("#66FFFFFF", Math.Max(1.1, width * 0.013)), new Point(cx - jw * 0.34, topY + jh * 0.24), new Point(cx - jw * 0.34, baseY - jh * 0.16));
    }

    private void DrawLanternMushroom(DrawingContext dc, double width, double height)
    {
        double cx = width * 0.17;
        double baseY = height * 0.80;
        double mw = width * 0.17;
        double mh = height * 0.22;
        double topY = baseY - mh;
        DrawLanternGlow(dc, cx, topY + mh * 0.32, mw * 2.0, mh * 1.3);
        Pen edge = Pn("#FFB04A3A", 1.3);

        // 菌柄
        var stem = new StreamGeometry();
        using (StreamGeometryContext ctx = stem.Open())
        {
            ctx.BeginFigure(new Point(cx - mw * 0.20, topY + mh * 0.36), true, true);
            ctx.LineTo(new Point(cx + mw * 0.20, topY + mh * 0.36), true, false);
            ctx.QuadraticBezierTo(new Point(cx + mw * 0.26, baseY - mh * 0.10), new Point(cx + mw * 0.34, baseY), true, false);
            ctx.LineTo(new Point(cx - mw * 0.34, baseY), true, false);
            ctx.QuadraticBezierTo(new Point(cx - mw * 0.26, baseY - mh * 0.10), new Point(cx - mw * 0.20, topY + mh * 0.36), true, false);
        }
        stem.Freeze();
        dc.DrawGeometry(Br("#FFFFF3DC"), Pn("#FFD8B98A", 1.2), stem);
        // 菌盖
        var cap = new StreamGeometry();
        using (StreamGeometryContext ctx = cap.Open())
        {
            ctx.BeginFigure(new Point(cx - mw * 0.50, topY + mh * 0.40), true, true);
            ctx.QuadraticBezierTo(new Point(cx - mw * 0.46, topY - mh * 0.04), new Point(cx, topY - mh * 0.06), true, false);
            ctx.QuadraticBezierTo(new Point(cx + mw * 0.46, topY - mh * 0.04), new Point(cx + mw * 0.50, topY + mh * 0.40), true, false);
            ctx.QuadraticBezierTo(new Point(cx, topY + mh * 0.48), new Point(cx - mw * 0.50, topY + mh * 0.40), true, false);
        }
        cap.Freeze();
        dc.DrawGeometry(Br("#FFE86A5A"), edge, cap);
        // 白色斑点
        dc.DrawEllipse(Br("#FFFFFBF2"), null, new Point(cx - mw * 0.24, topY + mh * 0.18), mw * 0.10, mh * 0.10);
        dc.DrawEllipse(Br("#FFFFFBF2"), null, new Point(cx + mw * 0.16, topY + mh * 0.08), mw * 0.08, mh * 0.08);
        dc.DrawEllipse(Br("#FFFFFBF2"), null, new Point(cx + mw * 0.30, topY + mh * 0.28), mw * 0.07, mh * 0.07);
        // 菌柄上的小灯窗
        dc.DrawRoundedRectangle(Br("#FFFFE27A"), Pn("#FFD8A85A", 1.0), new Rect(cx - mw * 0.09, topY + mh * 0.56, mw * 0.18, mh * 0.24), 3, 3);
        // 高光
        dc.DrawEllipse(Br("#66FFFFFF"), null, new Point(cx - mw * 0.28, topY + mh * 0.16), mw * 0.08, mh * 0.05);
    }

    private void DrawDozeZzz(DrawingContext dc, double width, double height)
    {
        double progress = 1.0 - _dozeAge / DozeDuration;
        for (int i = 0; i < 3; i++)
        {
            double t = (progress + i * 0.18) % 1.0;
            double alpha = Math.Sin(Math.PI * t) * 0.9;
            if (alpha <= 0.05) continue;
            double x = width * (0.72 + t * 0.10) + i * 2;
            double y = height * (0.30 - t * 0.20) - i * height * 0.03;
            DrawText(dc, "z", x, y, Math.Clamp(width * (0.075 + i * 0.012), 8, 16), ZBrush, alpha);
        }
    }

    private void DrawHearts(DrawingContext dc, double width, double height)
    {
        double progress = PetDuration - _petAge;
        double baseSize = width * 0.075;
        for (int i = 0; i < HeartOffsets.Length; i++)
        {
            double t = progress - i * 0.14;
            if (t <= 0 || t >= 1.25) continue;
            double k = t / 1.25;
            double alpha = Math.Sin(Math.PI * k);
            if (alpha <= 0.01) continue;
            double x = width * (0.5 + HeartOffsets[i]) + Math.Sin(t * 6.0 + i * 1.7) * width * 0.03;
            double y = height * 0.26 - k * height * 0.5;
            double s = baseSize * (0.65 + 0.35 * Math.Sin(Math.PI * Math.Min(1, k * 1.4))) * (i % 2 == 0 ? 1.0 : 0.8);
            dc.PushOpacity(alpha * 0.95);
            DrawHeart(dc, x, y, s, i % 2 == 0 ? HeartBrush : HeartLightBrush);
            dc.Pop();
        }
    }

    private static void DrawHeart(DrawingContext dc, double cx, double cy, double size, Brush brush)
    {
        var geo = new StreamGeometry();
        using (StreamGeometryContext ctx = geo.Open())
        {
            ctx.BeginFigure(new Point(cx, cy + size * 0.45), true, true);
            ctx.BezierTo(new Point(cx - size * 1.1, cy - size * 0.15), new Point(cx - size * 0.55, cy - size * 0.9), new Point(cx, cy - size * 0.32), true, false);
            ctx.BezierTo(new Point(cx + size * 0.55, cy - size * 0.9), new Point(cx + size * 1.1, cy - size * 0.15), new Point(cx, cy + size * 0.45), true, false);
        }
        geo.Freeze();
        dc.DrawGeometry(brush, null, geo);
    }

    private void DrawFishTreat(DrawingContext dc, double width, double height)
    {
        double t = FeedDuration - _feedAge;
        if (t < 0 || t > 1.7) return;
        double appear = Math.Clamp(t / 0.25, 0, 1);
        double eaten = Math.Clamp((t - 0.85) / 0.6, 0, 1);
        double alpha = (1.0 - eaten) * appear;
        if (alpha <= 0.01) return;

        double scale = (width / 120.0) * (0.9 + 0.1 * appear) * (1 - 0.55 * eaten);
        double x = width * 0.5;
        double y = height * (0.66 - 0.16 * Math.Clamp(t / 0.85, 0, 1)) - Math.Sin(_time * 6.0) * 1.5;
        dc.PushOpacity(alpha);
        var tail = new StreamGeometry();
        using (StreamGeometryContext ctx = tail.Open())
        {
            ctx.BeginFigure(new Point(x + 6 * scale, y), true, true);
            ctx.LineTo(new Point(x + 15 * scale, y - 6 * scale), true, false);
            ctx.LineTo(new Point(x + 15 * scale, y + 6 * scale), true, false);
        }
        tail.Freeze();
        dc.DrawGeometry(FishFinBrush, null, tail);
        dc.DrawEllipse(FishBrush, null, new Point(x, y), 9 * scale, 5.5 * scale);
        dc.DrawEllipse(FishBellyBrush, null, new Point(x - 1.5 * scale, y + 1.5 * scale), 5 * scale, 2.6 * scale);
        dc.DrawEllipse(WhiteBrush, null, new Point(x - 5 * scale, y - 1.5 * scale), 1.8 * scale, 1.8 * scale);
        dc.DrawEllipse(PupilBrush, null, new Point(x - 5.3 * scale, y - 1.4 * scale), 0.8 * scale, 0.8 * scale);
        dc.Pop();
    }

    private void DrawSpeechBubble(DrawingContext dc, double width, double height, string text, double age)
    {
        double alpha = Math.Clamp(age / 0.16, 0, 1) * Math.Clamp((SpeechDuration - age) / 0.35, 0, 1);
        if (alpha <= 0.01) return;

        double ppd = VisualTreeHelper.GetDpi(this).PixelsPerDip;
        double fontSize = Math.Clamp(width * 0.085, 9.5, 15.5);
        var formatted = new FormattedText(text, CultureInfo.CurrentUICulture, FlowDirection.LeftToRight,
            UiTypeface, fontSize, WhiteBrush, ppd)
        {
            MaxTextWidth = Math.Max(30, width - 20),
            TextAlignment = TextAlignment.Center,
        };
        double w = Math.Min(width - 2, Math.Max(34, formatted.Width + 16));
        double h = formatted.Height + 9;
        double x = (width - w) / 2;
        double y = Math.Max(1, 3 - age * 4);
        dc.PushOpacity(alpha);
        double radius = Math.Min(10, h / 2);
        dc.DrawRoundedRectangle(BubbleBrush, new Pen(BubbleBorderBrush, 1.0), new Rect(x, y, w, h), radius, radius);
        var tail = new StreamGeometry();
        using (StreamGeometryContext ctx = tail.Open())
        {
            ctx.BeginFigure(new Point(width * 0.5 - 5, y + h - 0.5), true, true);
            ctx.LineTo(new Point(width * 0.5, y + h + 6), true, false);
            ctx.LineTo(new Point(width * 0.5 + 5, y + h - 0.5), true, false);
        }
        tail.Freeze();
        dc.DrawGeometry(BubbleBrush, null, tail);
        dc.DrawText(formatted, new Point(x + (w - formatted.Width) / 2, y + (h - formatted.Height) / 2));
        dc.Pop();
    }

    private void DrawPet(DrawingContext dc)
    {
        double bob = Math.Sin(_time * 2.0) * 1.2 - _bounce * 1.8;
        GetActionMotion(out double actionScaleX, out double actionScaleY, out double actionRotate, out double actionDx, out double actionDy);
        double walkBob = _walking ? -Math.Abs(Math.Sin(_time * 9.0)) * 4.0 : 0;
        double walkRot = _walking ? Math.Sin(_time * 9.0) * 3.5 : 0;
        dc.PushTransform(new TranslateTransform(actionDx * 120.0, actionDy * 156.0 + walkBob));
        dc.PushTransform(new RotateTransform(actionRotate + walkRot, 60, 117));
        dc.PushTransform(new ScaleTransform(actionScaleX, actionScaleY, 60, 148));
        if (_skin == CatPetSkin.CompanionCat)
            DrawCompanionCat(dc, bob);
        else if (_skin == CatPetSkin.CompanionDeer)
            DrawCompanionDeer(dc, bob);
        else if (IsFeltSkin(_skin))
            DrawFeltPet(dc, bob);
        else if (IsPixelCompanion(_skin))
            DrawPixelCompanion(dc, bob);
        else if (IsCompanionSkin(_skin))
            DrawCompanionAnimal(dc, bob);
        else
            DrawFlatPet(dc, bob);

        if (Paused)
        {
            DrawText(dc, "z", 92, 22, 11, ZBrush, 0.9);
            DrawText(dc, "z", 99, 12, 9, ZBrush, 0.75);
        }
        dc.Pop();
        dc.Pop();
        dc.Pop();
    }

    /// <summary>键名气泡统一在互动/节日装饰之后绘制,避免被帽子等遮挡。</summary>
    private void DrawKeyNameOverlay(DrawingContext dc, double width, double height)
    {
        if (!ShowKeyNames || _keyAge >= KeyLabelDuration || string.IsNullOrEmpty(_keyLabel)) return;
        double progress = Math.Clamp((_keyAge - KeyLabelHold) / (KeyLabelDuration - KeyLabelHold), 0, 1);
        double travel = Math.Clamp(height * 0.13, 3, 22);
        double ppd = VisualTreeHelper.GetDpi(this).PixelsPerDip;
        double fontSize = Math.Clamp(width * 0.12, 10, 15);
        var label = new FormattedText(_keyLabel, CultureInfo.CurrentUICulture, FlowDirection.LeftToRight,
            UiTypeface, fontSize, WhiteBrush, ppd);
        double capWidth = Math.Max(fontSize + 9, label.Width + 12);
        double capHeight = Math.Max(fontSize + 6, label.Height + 4);
        double scale = Math.Min(1, (width - 2) / capWidth);
        double inset = travel * (1 - progress) + 1;
        dc.PushOpacity(1 - progress * progress);
        dc.PushTransform(new TranslateTransform((width - capWidth * scale) / 2, inset));
        dc.PushTransform(new ScaleTransform(scale, scale));
        dc.DrawRoundedRectangle(KeycapBase, null, new Rect(0, 2, capWidth, capHeight), 6, 6);
        dc.DrawRoundedRectangle(BubbleBrush, KeycapRim, new Rect(0, 0, capWidth, capHeight), 6, 6);
        dc.DrawLine(KeycapHighlight, new Point(5, 2.2), new Point(capWidth - 5, 2.2));
        dc.DrawText(label, new Point((capWidth - label.Width) / 2, (capHeight - label.Height) / 2));
        dc.Pop();
        dc.Pop();
        dc.Pop();
    }

    /// <summary>计算当前空闲小动作的身体形变(相对比例)。</summary>
    private void GetActionMotion(out double scaleX, out double scaleY, out double rotate, out double dx, out double dy)
    {
        scaleX = 1.0;
        scaleY = 1.0;
        rotate = 0.0;
        dx = 0.0;
        dy = 0.0;
        if (_action == PetAction.None) return;

        double t = Math.Clamp(_actionAge / Math.Max(0.01, _actionDuration), 0, 1);
        double bell = Math.Sin(Math.PI * t);
        switch (_action)
        {
            case PetAction.Stretch:
                scaleY = 1.0 + 0.17 * bell;
                scaleX = 1.0 - 0.08 * bell;
                rotate = Math.Sin(t * Math.PI * 2.0) * 2.5 * bell;
                break;
            case PetAction.Groom:
                rotate = Math.Sin(t * Math.PI * 8.0) * 4.5 * bell;
                dx = Math.Sin(t * Math.PI * 6.0) * 0.018 * bell;
                scaleY = 1.0 - 0.025 * bell;
                break;
            case PetAction.EarFlick:
                rotate = Math.Sin(t * Math.PI * 10.0) * 4.0 * bell;
                scaleY = 1.0 + 0.03 * Math.Sin(t * Math.PI * 6.0) * bell;
                break;
            case PetAction.TailChase:
                rotate = t * 360.0 * 1.5;
                scaleX = 0.94 + 0.06 * bell;
                scaleY = 0.94 + 0.06 * bell;
                dy = -0.02 * bell;
                break;
            case PetAction.Roll:
                rotate = Math.Sin(t * Math.PI * 2.0) * 24.0;
                dx = Math.Sin(t * Math.PI * 2.0) * 0.05;
                dy = -Math.Abs(Math.Sin(t * Math.PI * 2.0)) * 0.035;
                break;
            case PetAction.Sneeze:
            {
                double windUp = Math.Sin(Math.PI * Math.Clamp(t / 0.38, 0, 1));
                double burst = Math.Exp(-Math.Pow((t - 0.46) / 0.13, 2));
                scaleY = 1.0 - 0.09 * windUp + 0.13 * burst;
                scaleX = 1.0 + 0.07 * windUp - 0.06 * burst;
                rotate = t > 0.42 && t < 0.78 ? Math.Sin(t * Math.PI * 24.0) * 4.5 : 0;
                break;
            }
            case PetAction.Scratch:
                rotate = Math.Sin(t * Math.PI * 10.0) * 3.2 * bell;
                dx = Math.Sin(t * Math.PI * 8.0) * 0.022 * bell;
                scaleY = 1.0 - 0.02 * bell;
                break;
            case PetAction.LookAround:
                rotate = Math.Sin(t * Math.PI * 2.0) * 3.0 * bell;
                break;
            case PetAction.Startle:
            {
                double jump = Math.Exp(-Math.Pow((t - 0.18) / 0.16, 2));
                dy = -0.10 * jump;
                scaleY = 1.0 + 0.08 * jump;
                scaleX = 1.0 - 0.05 * jump;
                rotate = Math.Sin(t * Math.PI * 12.0) * 5.0 * (1.0 - t);
                break;
            }
        }
    }

    private enum FlatEarKind { Cat, Bear, Rabbit, None }
    private enum FlatTailKind { CurlLeft, CurlRight, Fluffy, Round, Dino, None }

    private sealed class FlatLook
    {
        public string Fur = "#FFFFF8EF";
        public string Belly = "#FFFFFCF7";
        public string Outline = "#FFBFA28A";
        public string InnerEar = "#FFF4C9AC";
        public string Stripe = "#FFF2D3B8";
        public string Nose = "#FFF29AA8";
        public string Mouth = "#FFB89B82";
        public string Blush = "#66F4A9A2";
        public string Eye = "#FF4B3B33";
        public string? Pupil;
        public string? TailColor;
        public string? HeadPatch;
        public string? FaceMask;
        public string? CheekPuff;
        public string? Beak;
        public string? FootColor;
        public FlatEarKind Ear = FlatEarKind.Cat;
        public FlatTailKind Tail = FlatTailKind.CurlLeft;
        public bool Whiskers;
        public bool HeadStripes = true;
        public bool HeadSpikes;
        public bool FlapArms;
    }

    private static readonly Dictionary<CatPetSkin, FlatLook> FlatLooks = CreateFlatLooks();

    private static Dictionary<CatPetSkin, FlatLook> CreateFlatLooks()
    {
        return new Dictionary<CatPetSkin, FlatLook>
        {
            [CatPetSkin.WhiteCat] = new FlatLook(),
            [CatPetSkin.Rabbit] = new FlatLook
            {
                Fur = "#FFFFF9F4", Belly = "#FFFFFFFF", Outline = "#FFC4A99B", InnerEar = "#FFF6B8C4",
                Nose = "#FFF29AA8", Mouth = "#FFC4A99B", Blush = "#77F4A9B2",
                Ear = FlatEarKind.Rabbit, Tail = FlatTailKind.Round, HeadStripes = false,
            },
            [CatPetSkin.Shiba] = new FlatLook
            {
                Fur = "#FFF5C48E", Belly = "#FFFFF6E6", Outline = "#FFB88C63", InnerEar = "#FFF7E3CE",
                FaceMask = "#FFFFF6E6", Nose = "#FF5C4638", Mouth = "#FF8C6B55", Blush = "#88F09A7F",
                Ear = FlatEarKind.Cat, Tail = FlatTailKind.CurlRight, HeadStripes = false,
            },
            [CatPetSkin.Fox] = new FlatLook
            {
                Fur = "#FFF4A96A", Belly = "#FFFFF7EF", Outline = "#FFB97948", InnerEar = "#FFFFE0C8",
                FaceMask = "#FFFFF7EF", Nose = "#FF5C4638", Mouth = "#FF8C6B55", Blush = "#88F09A7F",
                Ear = FlatEarKind.Cat, Tail = FlatTailKind.Fluffy, TailColor = "#FFF4A96A", HeadStripes = false,
            },
            [CatPetSkin.RedPanda] = new FlatLook
            {
                Fur = "#FFE9956C", Belly = "#FFFFF4E8", Outline = "#FFA96546", InnerEar = "#FFFBE3D2",
                FaceMask = "#FFFFF4E8", Stripe = "#FFC97A55", Nose = "#FF5C4638", Mouth = "#FF8C6B55",
                Blush = "#88F09A7F", Ear = FlatEarKind.Cat, Tail = FlatTailKind.Fluffy,
                TailColor = "#FFE9956C", HeadStripes = false,
            },
            [CatPetSkin.Penguin] = new FlatLook
            {
                Fur = "#FF6E86AD", Belly = "#FFFFF9F2", Outline = "#FF4B6084", FaceMask = "#FFFFF9F2",
                Beak = "#FFF6A65B", Mouth = "#FFD98A3F", Eye = "#FF3B3F52", Blush = "#77F4A9A2",
                Ear = FlatEarKind.None, Tail = FlatTailKind.None, HeadStripes = false,
                FlapArms = true, FootColor = "#FFF6A65B",
            },
            [CatPetSkin.Dino] = new FlatLook
            {
                Fur = "#FFA9D8B8", Belly = "#FFE4F4E8", Outline = "#FF6FA987", Stripe = "#FF7DBF99",
                Nose = "#FF6FA987", Mouth = "#FF6FA987", Eye = "#FF3F5C4B", Blush = "#66F4A9A2",
                Ear = FlatEarKind.None, Tail = FlatTailKind.Dino, HeadStripes = false, HeadSpikes = true,
            },
            [CatPetSkin.Hamster] = new FlatLook
            {
                Fur = "#FFF6D7A5", Belly = "#FFFFF9EE", Outline = "#FFC29A6B", InnerEar = "#FFF5B9B0",
                CheekPuff = "#FFFFF9EE", Nose = "#FFF29AA8", Mouth = "#FFC29A6B", Blush = "#88F4A9A2",
                Ear = FlatEarKind.Bear, Tail = FlatTailKind.Round, HeadStripes = false,
            },
            [CatPetSkin.BongoCat] = new FlatLook
            {
                Fur = "#FFFFF9F4", Belly = "#FFFFFFFF", Outline = "#FFBFA28A", InnerEar = "#FFF4C9AC",
                HeadPatch = "#FF4D4956", TailColor = "#FF4D4956", Nose = "#FFF29AA8", Mouth = "#FFB89B82",
                Ear = FlatEarKind.Cat, Tail = FlatTailKind.CurlLeft, HeadStripes = false,
            },
            [CatPetSkin.KuroBlack] = new FlatLook
            {
                Fur = "#FF3A3742", Belly = "#FF45414F", Outline = "#FF24212B", InnerEar = "#FFC98F98",
                Stripe = "#FF4A4654", Nose = "#FFE8A0AA", Mouth = "#FFC9C2CC", Eye = "#FFF2DA74",
                Pupil = "#FF2B2833", Blush = "#55E58F9B", TailColor = "#FF3A3742", HeadStripes = false,
                Whiskers = true,
            },
            [CatPetSkin.KuroOrangeWhite] = new FlatLook
            {
                Fur = "#FFFFF8EF", Belly = "#FFFFFFFF", Outline = "#FFBFA28A", InnerEar = "#FFF4C9AC",
                HeadPatch = "#FFF2B27A", TailColor = "#FFF2B27A", Nose = "#FFF29AA8", Mouth = "#FFB89B82",
                Ear = FlatEarKind.Cat, Tail = FlatTailKind.CurlLeft, HeadStripes = false,
            },
            [CatPetSkin.KuroShorthair] = new FlatLook
            {
                Fur = "#FFD5D9DC", Belly = "#FFFFF8EF", Outline = "#FF8E979E", InnerEar = "#FFF4C9AC",
                Stripe = "#FF9AA0A6", FaceMask = "#FFFFF8EF", Nose = "#FFF29AA8", Mouth = "#FF8E979E",
                Ear = FlatEarKind.Cat, Tail = FlatTailKind.CurlLeft, TailColor = "#FFD5D9DC", Whiskers = true,
            },
            [CatPetSkin.KuroSiamese] = new FlatLook
            {
                Fur = "#FFF7EFE3", Belly = "#FFFFFBF4", Outline = "#FFB9A58F", InnerEar = "#FF8A6A5A",
                HeadPatch = "#FF6B5145", TailColor = "#FF6B5145", FootColor = "#FF6B5145",
                Nose = "#FF8A6A5A", Mouth = "#FF9A8471", Eye = "#FF6FAFD4", Pupil = "#FF2B2833",
                Ear = FlatEarKind.Cat, Tail = FlatTailKind.CurlLeft, HeadStripes = false,
            },
            [CatPetSkin.PixelCat] = new FlatLook
            {
                Fur = "#FFC4D0E0", Belly = "#FFF5F8FC", Outline = "#FF8FA3BD", InnerEar = "#FFF4C9AC",
                FaceMask = "#FFF5F8FC", Nose = "#FFF29AA8", Mouth = "#FF8FA3BD", Eye = "#FF3E4A5C",
                Ear = FlatEarKind.Cat, Tail = FlatTailKind.CurlLeft, TailColor = "#FFC4D0E0",
            },
        };
    }

    internal static bool IsCompanionSkin(CatPetSkin skin) =>
        (skin is CatPetSkin.CompanionCat or CatPetSkin.CompanionRabbit or CatPetSkin.CompanionFox
            or CatPetSkin.CompanionPenguin or CatPetSkin.CompanionDeer) || IsPixelCompanion(skin) || IsFeltSkin(skin);

    internal static bool IsFeltSkin(CatPetSkin skin) =>
        skin is CatPetSkin.FeltBear or CatPetSkin.FeltBunny or CatPetSkin.FeltPenguin;

    internal static bool IsPixelCompanion(CatPetSkin skin) => skin is CatPetSkin.CompanionPixelBlue
        or CatPetSkin.CompanionPixelFlame or CatPetSkin.CompanionPixelDrop or CatPetSkin.CompanionPixelOwl
        or CatPetSkin.CompanionPixelSprout or CatPetSkin.CompanionPixelRock or CatPetSkin.CompanionPixelTv
        or CatPetSkin.CompanionPixelStack;

    private double CompanionIdlePhase => IsCompanionSkin(_skin) && _dozeAge <= 0
        ? _time % 2.8 : 0;

    private double CompanionIdleMotion
    {
        get
        {
            double phase = CompanionIdlePhase;
            return phase < 1 ? Math.Sin(Math.PI * phase) * Math.Sin(phase * Math.PI * 3) : 0;
        }
    }

    private static readonly Geometry CompanionEars = Geometry.Parse("M30,71 Q25,58 29,41 Q32,37 48,56 L70,56 Q84,39 89,41 Q94,53 88,71 Z");
    private static readonly Geometry CompanionInnerEars = Geometry.Parse("M32,49 L35,61 L43,57 Z M85,49 L76,57 L85,62 Z");

    private void DrawCompanionCat(DrawingContext dc, double bob)
    {
        Brush fur = Br("#FFFFBD76");
        Brush cream = Br("#FFFFEACB");
        Brush pink = Br("#FFFFA6A3");
        Brush ink = Br("#FF533746");
        Pen outline = Pn("#FF925B57", 2.3);
        Pen stripes = Pn("#FFE58758", 3.4);
        double swing = CompanionIdleMotion;
        dc.DrawEllipse(Br("#22000000"), null, new Point(61, 138), 40, 5);
        var tail = new StreamGeometry();
        using (StreamGeometryContext curve = tail.Open())
        {
            curve.BeginFigure(new Point(78, 121), false, false);
            curve.BezierTo(new Point(113, 131), new Point(114 + swing * 5, 101),
                new Point(97 + swing * 11, 96 - swing * 15), true, false);
        }
        dc.DrawGeometry(null, Pn("#FF925B57", 17), tail);
        dc.DrawGeometry(null, Pn("#FFEE9A61", 12.4), tail);

        dc.DrawEllipse(fur, outline, new Point(60, 112), 30, 25);
        dc.DrawEllipse(cream, null, new Point(59, 116), 17, 18);
        double stride = _walking ? Math.Sin(_time * 9) * 4 : 0;
        double stretch = _action == PetAction.Stretch ? Math.Sin(Math.PI * _actionAge / _actionDuration) : 0;
        double leftPaw = 132 - _pawLeft * 17 - stretch * 20 - stride;
        double rightPaw = 132 - _pawRight * 17 - stretch * 20 + stride;
        dc.DrawEllipse(cream, outline, new Point(43 - stretch * 8, leftPaw), 9, 6);
        dc.DrawEllipse(cream, outline, new Point(74 + stretch * 8, rightPaw), 9, 6);

        double lookX = _facing * _lookX;
        dc.PushTransform(new TranslateTransform(lookX * 8, bob + _lookY * 4));
        dc.PushTransform(new RotateTransform(lookX * 11, 59, 78));
        dc.DrawGeometry(fur, outline, CompanionEars);
        dc.DrawGeometry(pink, null, CompanionInnerEars);
        dc.DrawEllipse(fur, outline, new Point(59, 77), 35, 26);
        dc.DrawLine(stripes, new Point(53, 53), new Point(55, 61));
        dc.DrawLine(stripes, new Point(60, 52), new Point(60, 60));
        dc.DrawLine(stripes, new Point(67, 53), new Point(65, 61));
        dc.DrawEllipse(cream, null, new Point(59, 88), 20, 12);
        dc.DrawEllipse(pink, null, new Point(37, 83), 4, 2);
        dc.DrawEllipse(pink, null, new Point(81, 83), 4, 2);
        double eyeOffset = lookX * 2;
        if (EyesClosed || EyesHappy)
        {
            DrawClosedEye(dc, 45 + eyeOffset, 76, Pn("#FF533746", 2));
            DrawClosedEye(dc, 73 + eyeOffset, 76, Pn("#FF533746", 2));
        }
        else
        {
            dc.DrawEllipse(ink, null, new Point(45 + eyeOffset, 76), 3, 4.4);
            dc.DrawEllipse(ink, null, new Point(73 + eyeOffset, 76), 3, 4.4);
            dc.DrawEllipse(WhiteBrush, null, new Point(44 + eyeOffset, 74.5), 0.9, 0.9);
            dc.DrawEllipse(WhiteBrush, null, new Point(72 + eyeOffset, 74.5), 0.9, 0.9);
        }
        dc.DrawEllipse(pink, null, new Point(59, 85), 3.3, 2.4);
        Pen mouth = Pn("#FF925B57", 1.35);
        dc.DrawGeometry(null, mouth, ArcGeometry(new Point(59, 87), new Point(56, 93), new Point(53, 89)));
        dc.DrawGeometry(null, mouth, ArcGeometry(new Point(59, 87), new Point(62, 93), new Point(65, 89)));
        dc.Pop();
        dc.Pop();
    }

    private static readonly Geometry FoxEars = Geometry.Parse("M29,72 Q24,57 25,41 Q43,43 51,58 L69,58 Q77,43 95,41 Q96,57 91,72 Z");
    private static readonly Geometry FoxInnerEars = Geometry.Parse("M30,48 Q40,50 44,59 L32,65 Z M90,48 Q80,50 76,59 L88,65 Z");
    private static readonly Geometry FoxCheeks = Geometry.Parse("M27,78 Q46,75 60,88 Q74,75 93,78 Q86,101 60,104 Q34,101 27,78 Z");
    private static readonly Geometry FoxTail = Geometry.Parse("M77,122 C88,112 93,115 104,96 C119,117 108,137 88,137 Q80,137 77,122 Z");
    private static readonly Geometry FoxTailTip = Geometry.Parse("M97,107 Q102,101 104,96 Q112,107 111,116 L105,115 L104,119 Z");
    private static readonly Geometry PenguinFace = Geometry.Parse("M60,65 C37,48 23,75 32,94 C38,108 82,108 88,94 C97,75 83,48 60,65 Z");
    private static readonly Geometry PenguinBeak = Geometry.Parse("M53,83 Q60,79 67,83 Q64,89 60,90 Q56,89 53,83 Z");

    private void DrawCompanionAnimal(DrawingContext dc, double bob)
    {
        bool rabbit = _skin == CatPetSkin.CompanionRabbit;
        bool fox = _skin == CatPetSkin.CompanionFox;
        Brush coat = Br(rabbit ? "#FFFFE6EB" : fox ? "#FFFFA568" : "#FF465776");
        Brush cream = Br(rabbit ? "#FFFFF9FA" : fox ? "#FFFFECCF" : "#FFF2F8FF");
        Brush blush = Br("#FFFFA6AB");
        Brush ink = Br("#FF372C3B");
        Brush gold = Br("#FFFFBD61");
        Pen outline = Pn(rabbit ? "#FF956C87" : fox ? "#FF8E5148" : "#FF293550", 2.3);
        double motion = CompanionIdleMotion;
        double stride = _walking ? Math.Sin(_time * 9) * 4 : 0;
        double stretch = _action == PetAction.Stretch ? Math.Sin(Math.PI * _actionAge / _actionDuration) : 0;

        dc.DrawEllipse(Br("#22000000"), null, new Point(60, 140), 39, 5);
        if (!fox && !rabbit)
            dc.PushTransform(new RotateTransform(motion * 9 + stride * 0.7, 60, 133));
        if (fox)
        {
            dc.PushTransform(new RotateTransform(motion * 23, 83, 127));
            dc.DrawGeometry(coat, outline, FoxTail);
            dc.DrawGeometry(cream, null, FoxTailTip);
            dc.Pop();
        }
        else if (rabbit)
        {
            dc.DrawEllipse(cream, outline, new Point(86, 124), 11, 10);
        }

        dc.DrawEllipse(coat, outline, new Point(60, 114), 31, 25);
        dc.DrawEllipse(cream, null, new Point(60, 118), 22, 17);
        if (!fox && !rabbit)
        {
            dc.DrawEllipse(gold, outline, new Point(44, 136 - stride), 10, 4.5);
            dc.DrawEllipse(gold, outline, new Point(76, 136 + stride), 10, 4.5);
        }
        double pawY = rabbit || fox ? 132 : 117;
        dc.DrawEllipse(rabbit || fox ? cream : coat, outline,
            new Point(40 - stretch * 5, pawY - _pawLeft * 17 - stretch * 14 - stride), 8, 5.5);
        dc.DrawEllipse(rabbit || fox ? cream : coat, outline,
            new Point(80 + stretch * 5, pawY - _pawRight * 17 - stretch * 14 + stride), 8, 5.5);

        double lookX = _facing * _lookX;
        dc.PushTransform(new TranslateTransform(lookX * 7, bob + _lookY * 4));
        dc.PushTransform(new RotateTransform(lookX * 10, 60, 80));
        if (rabbit)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                double x = 60 + side * 16;
                double angle = side * 14 + motion * (side < 0 ? 19 : 8);
                dc.PushTransform(new RotateTransform(angle, x, 63));
                dc.DrawEllipse(coat, outline, new Point(x, 46), 10, 24);
                dc.DrawEllipse(blush, null, new Point(x, 44), 5, 16);
                dc.Pop();
            }
        }
        else if (fox)
        {
            dc.DrawGeometry(coat, outline, FoxEars);
            dc.DrawGeometry(blush, null, FoxInnerEars);
        }
        dc.DrawEllipse(coat, outline, new Point(60, 80), 35, 25);
        if (fox)
            dc.DrawGeometry(cream, null, FoxCheeks);
        else if (rabbit)
            dc.DrawEllipse(cream, null, new Point(60, 88), 26, 14);
        else
            dc.DrawGeometry(cream, null, PenguinFace);

        dc.DrawEllipse(blush, null, new Point(39, 85), 4.5, 2.3);
        dc.DrawEllipse(blush, null, new Point(81, 85), 4.5, 2.3);
        for (int side = -1; side <= 1; side += 2)
        {
            double x = 60 + side * 14 + lookX * 2;
            if (EyesClosed || EyesHappy)
                DrawClosedEye(dc, x, 77, Pn("#FF372C3B", 2));
            else
            {
                dc.DrawEllipse(ink, null, new Point(x, 77), 3, 4.2);
                dc.DrawEllipse(WhiteBrush, null, new Point(x - 0.8, 75.7), 0.85, 0.85);
            }
        }
        if (rabbit || fox)
        {
            dc.DrawEllipse(fox ? ink : blush, null, new Point(60, 85), 3.2, 2.3);
            Pen mouth = Pn("#FF795462", 1.25);
            dc.DrawGeometry(null, mouth, ArcGeometry(new Point(60, 87), new Point(57, 94), new Point(54, 90)));
            dc.DrawGeometry(null, mouth, ArcGeometry(new Point(60, 87), new Point(63, 94), new Point(66, 90)));
        }
        else
        {
            dc.DrawGeometry(gold, Pn("#FFB87345", 1), PenguinBeak);
        }
        dc.Pop();
        dc.Pop();
        if (!fox && !rabbit) dc.Pop();
    }

    private static readonly Geometry DeerEars = Geometry.Parse("M29,78 Q17,64 22,52 Q31,48 41,64 L79,64 Q89,48 98,52 Q103,64 91,78 Z");

    private void DrawCompanionDeer(DrawingContext dc, double bob)
    {
        Brush coat = Br("#FFF2C28E");
        Brush cream = Br("#FFFFF5E6");
        Brush blush = Br("#FFFFA6AB");
        Brush ink = Br("#FF3D2C2A");
        Brush antler = Br("#FFD9A36A");
        Pen outline = Pn("#FFA06A45", 2.3);
        Pen antlerOutline = Pn("#FF8A5A36", 3.4);
        Pen antlerPen = Pn("#FFD9A36A", 2.2);
        double motion = CompanionIdleMotion;
        double stride = _walking ? Math.Sin(_time * 9) * 4 : 0;
        double stretch = _action == PetAction.Stretch ? Math.Sin(Math.PI * _actionAge / _actionDuration) : 0;

        dc.DrawEllipse(Br("#22000000"), null, new Point(60, 140), 39, 5);

        // 小尾巴
        dc.PushTransform(new RotateTransform(motion * 18, 86, 126));
        dc.DrawEllipse(cream, outline, new Point(88, 125), 9, 8);
        dc.Pop();

        // 身体与肚皮
        dc.DrawEllipse(coat, outline, new Point(60, 114), 31, 25);
        dc.DrawEllipse(cream, null, new Point(60, 118), 21, 17);
        // 背上的小鹿斑点
        dc.DrawEllipse(cream, null, new Point(79, 105), 3.6, 3.0);
        dc.DrawEllipse(cream, null, new Point(85, 113), 2.8, 2.4);
        dc.DrawEllipse(cream, null, new Point(74, 99), 2.4, 2.0);

        // 前爪(敲键盘时交替抬起)
        double pawY = 132;
        dc.DrawEllipse(cream, outline, new Point(40 - stretch * 5, pawY - _pawLeft * 17 - stretch * 14 - stride), 8.5, 5.8);
        dc.DrawEllipse(cream, outline, new Point(80 + stretch * 5, pawY - _pawRight * 17 - stretch * 14 + stride), 8.5, 5.8);

        double lookX = _facing * _lookX;
        dc.PushTransform(new TranslateTransform(lookX * 7, bob + _lookY * 4));
        dc.PushTransform(new RotateTransform(lookX * 10 + motion * 2.5, 60, 80));

        // 小鹿耳朵
        dc.DrawGeometry(coat, outline, DeerEars);
        dc.DrawEllipse(blush, null, new Point(31, 63), 4.2, 6.8);
        dc.DrawEllipse(blush, null, new Point(89, 63), 4.2, 6.8);

        // 小鹿角
        double sway = motion * 1.6;
        DrawAntler(dc, 47, 57, -1, sway, antlerOutline, antlerPen);
        DrawAntler(dc, 73, 57, 1, sway, antlerOutline, antlerPen);

        // 脑袋
        dc.DrawEllipse(coat, outline, new Point(60, 80), 35, 25);
        dc.DrawEllipse(cream, null, new Point(60, 89), 20, 12);
        // 额头小斑点
        dc.DrawEllipse(cream, null, new Point(52, 62), 2.4, 2.4);
        dc.DrawEllipse(cream, null, new Point(60, 58), 2.8, 2.8);
        dc.DrawEllipse(cream, null, new Point(68, 62), 2.4, 2.4);

        dc.DrawEllipse(blush, null, new Point(38, 86), 4.5, 2.3);
        dc.DrawEllipse(blush, null, new Point(82, 86), 4.5, 2.3);

        for (int side = -1; side <= 1; side += 2)
        {
            double x = 60 + side * 14 + lookX * 2;
            if (EyesClosed || EyesHappy)
                DrawClosedEye(dc, x, 78, Pn("#FF3D2C2A", 2));
            else
            {
                dc.DrawEllipse(ink, null, new Point(x, 78), 3.1, 4.4);
                dc.DrawEllipse(WhiteBrush, null, new Point(x - 0.8, 76.6), 0.9, 0.9);
            }
        }
        dc.DrawEllipse(Br("#FF9A5C55"), null, new Point(60, 86), 3.2, 2.3);
        Pen mouth = Pn("#FF8A5A45", 1.25);
        dc.DrawGeometry(null, mouth, ArcGeometry(new Point(60, 88), new Point(57, 94), new Point(54, 90)));
        dc.DrawGeometry(null, mouth, ArcGeometry(new Point(60, 88), new Point(63, 94), new Point(66, 90)));

        dc.Pop();
        dc.Pop();
    }

    private static void DrawAntler(DrawingContext dc, double x, double y, int dir, double sway, Pen outline, Pen fill)
    {
        var g = new StreamGeometry();
        using (StreamGeometryContext ctx = g.Open())
        {
            ctx.BeginFigure(new Point(x, y), false, false);
            ctx.QuadraticBezierTo(new Point(x + dir * 2 + sway, y - 10), new Point(x + dir * 7 + sway, y - 18), true, false);
            ctx.BeginFigure(new Point(x + dir * 2 + sway * 0.6, y - 8), false, false);
            ctx.LineTo(new Point(x + dir * 10 + sway * 0.6, y - 14), true, false);
            ctx.BeginFigure(new Point(x + dir * 4 + sway, y - 13), false, false);
            ctx.LineTo(new Point(x + dir * 12 + sway, y - 21), true, false);
        }
        g.Freeze();
        dc.DrawGeometry(null, outline, g);
        dc.DrawGeometry(null, fill, g);
    }

    private static readonly Dictionary<CatPetSkin, string> FeltSkins = new()
    {
        [CatPetSkin.FeltBear] = "feltbear.png",
        [CatPetSkin.FeltBunny] = "feltbunny.png",
        [CatPetSkin.FeltPenguin] = "feltpenguin.png",
    };

    private static readonly Dictionary<CatPetSkin, BitmapSource?> FeltCache = new();

    private static BitmapSource? GetFeltBitmap(CatPetSkin skin)
    {
        if (FeltCache.TryGetValue(skin, out BitmapSource? cached)) return cached;
        BitmapSource? bmp = null;
        try
        {
            var image = new BitmapImage();
            image.BeginInit();
            image.UriSource = new Uri("pack://application:,,,/data/petart/" + FeltSkins[skin], UriKind.Absolute);
            image.CacheOption = BitmapCacheOption.OnLoad;
            image.EndInit();
            image.Freeze();
            bmp = image;
        }
        catch
        {
            bmp = null;
        }
        FeltCache[skin] = bmp;
        return bmp;
    }

    private void DrawFeltPet(DrawingContext dc, double bob)
    {
        double motion = CompanionIdleMotion;
        double lookX = _facing * _lookX;
        double tap = Math.Max(_pawLeft, _pawRight);
        dc.DrawEllipse(Br("#26000000"), null, new Point(60, 139), 36, 5.5);
        dc.PushTransform(new TranslateTransform(lookX * 3, bob + _lookY * 3));
        dc.PushTransform(new RotateTransform(lookX * 6 + motion * 2.5 + (_pawRight - _pawLeft) * 4, 60, 132));
        dc.PushTransform(new ScaleTransform(1 + tap * 0.025, 1 - tap * 0.035, 60, 138));
        BitmapSource? bmp = GetFeltBitmap(_skin);
        if (bmp != null)
        {
            dc.DrawImage(bmp, new Rect(4, 28, 112, 112));
        }
        else
        {
            DrawCompanionAnimal(dc, bob);
        }
        dc.Pop();
        dc.Pop();
        dc.Pop();

        if (_pawLeft > 0.15 || _pawRight > 0.15)
        {
            Brush puff = Br("#B3FFFFFF");
            if (_pawLeft > 0.15)
            {
                dc.DrawEllipse(puff, null, new Point(34, 132 - _pawLeft * 4), 3.2 * _pawLeft, 2.2 * _pawLeft);
                dc.DrawEllipse(puff, null, new Point(27, 126 - _pawLeft * 4), 2.0 * _pawLeft, 1.5 * _pawLeft);
            }
            if (_pawRight > 0.15)
            {
                dc.DrawEllipse(puff, null, new Point(86, 132 - _pawRight * 4), 3.2 * _pawRight, 2.2 * _pawRight);
                dc.DrawEllipse(puff, null, new Point(93, 126 - _pawRight * 4), 2.0 * _pawRight, 1.5 * _pawRight);
            }
        }
    }

    private const double PxUnit = 4.0;
    private const double PxX = 12.0;
    private const double PxY = 26.0;

    private static void PxRect(DrawingContext dc, double x, double y, double w, double h, Brush fill) =>
        dc.DrawRectangle(fill, null, new Rect(PxX + x * PxUnit, PxY + y * PxUnit, w * PxUnit + 0.4, h * PxUnit + 0.4));

    private static void PxBox(DrawingContext dc, double x, double y, double w, double h, Brush fill, Brush? outline)
    {
        if (outline != null) PxRect(dc, x - 1, y - 1, w + 2, h + 2, outline);
        PxRect(dc, x, y, w, h, fill);
    }

    private static void PxEllipse(DrawingContext dc, double cx, double cy, double rx, double ry, Brush fill, Brush? outline)
    {
        if (rx <= 0 || ry <= 0) return;
        int x0 = (int)Math.Floor(cx - rx - 1.2);
        int x1 = (int)Math.Ceiling(cx + rx + 1.2);
        int y0 = (int)Math.Floor(cy - ry - 1.2);
        int y1 = (int)Math.Ceiling(cy + ry + 1.2);
        for (int y = y0; y <= y1; y++)
        {
            for (int x = x0; x <= x1; x++)
            {
                double dx = x + 0.5 - cx;
                double dy = y + 0.5 - cy;
                bool inside = dx * dx / (rx * rx) + dy * dy / (ry * ry) <= 1.0;
                if (inside)
                {
                    PxRect(dc, x, y, 1, 1, fill);
                }
                else if (outline != null)
                {
                    double ox = dx / (rx + 1.0);
                    double oy = dy / (ry + 1.0);
                    if (ox * ox + oy * oy <= 1.0) PxRect(dc, x, y, 1, 1, outline);
                }
            }
        }
    }

    private void DrawPixelCompanion(DrawingContext dc, double bob)
    {
        double motion = CompanionIdleMotion;
        double lookX = _facing * _lookX;
        double stretch = _action == PetAction.Stretch ? Math.Sin(Math.PI * _actionAge / _actionDuration) : 0;
        int tapL = (int)Math.Round(_pawLeft * 2);
        int tapR = (int)Math.Round(_pawRight * 2);
        int armLift = (int)Math.Round(stretch * 2);
        bool closed = EyesClosed || EyesHappy;
        double squash = Math.Max(_pawLeft, _pawRight);

        dc.DrawEllipse(Br("#22000000"), null, new Point(60, 139), 33, 4.5);
        dc.PushTransform(new TranslateTransform(lookX * 4, bob + _lookY * 3));
        dc.PushTransform(new RotateTransform(lookX * 7 + motion * 2.2, 60, 100));
        dc.PushTransform(new ScaleTransform(1.0 + squash * 0.03, 1.0 - squash * 0.04, 60, 132));

        switch (_skin)
        {
            case CatPetSkin.CompanionPixelBlue:
                DrawPixelBlue(dc, tapL, tapR, armLift, closed);
                break;
            case CatPetSkin.CompanionPixelFlame:
                DrawPixelFlame(dc, tapL, tapR, armLift, closed);
                break;
            case CatPetSkin.CompanionPixelDrop:
                DrawPixelDrop(dc, tapL, tapR, armLift, closed);
                break;
            case CatPetSkin.CompanionPixelOwl:
                DrawPixelOwl(dc, tapL, tapR, armLift, closed, lookX);
                break;
            case CatPetSkin.CompanionPixelSprout:
                DrawPixelSprout(dc, tapL, tapR, armLift, closed);
                break;
            case CatPetSkin.CompanionPixelRock:
                DrawPixelRock(dc, tapL, tapR, armLift, closed);
                break;
            case CatPetSkin.CompanionPixelTv:
                DrawPixelTv(dc, tapL, tapR, armLift, closed);
                break;
            case CatPetSkin.CompanionPixelStack:
                DrawPixelStack(dc, tapL, tapR, armLift, closed);
                break;
        }

        dc.Pop();
        dc.Pop();
        dc.Pop();
    }

    private static void DrawPixelBlue(DrawingContext dc, int tapL, int tapR, int armLift, bool closed)
    {
        Brush outline = Br("#FF20243A");
        Brush hood = Br("#FF4F7BFF");
        Brush hoodLight = Br("#FF86A8FF");
        Brush hoodDark = Br("#FF2F55C8");
        Brush screen = Br("#FF17213A");
        Brush cyan = Br("#FF7FE7FF");
        Brush dim = Br("#FF3D7C99");
        Brush blush = Br("#FFFF9DB0");

        PxBox(dc, 8, 23 - tapL, 3, 2, hoodDark, outline);
        PxBox(dc, 13, 23 - tapR, 3, 2, hoodDark, outline);
        PxBox(dc, 4, 17 - armLift, 2, 3, hood, outline);
        PxBox(dc, 18, 17 - armLift, 2, 3, hood, outline);
        PxEllipse(dc, 12, 19.5, 5, 4, hood, outline);
        PxEllipse(dc, 12, 20, 2.5, 2.2, hoodLight, null);

        PxEllipse(dc, 4.5, 10, 1.8, 2.5, hoodDark, outline);
        PxEllipse(dc, 19.5, 10, 1.8, 2.5, hoodDark, outline);
        PxEllipse(dc, 12, 9.5, 8.5, 8, hood, outline);
        PxEllipse(dc, 9, 5.8, 3, 2.2, hoodLight, null);

        PxBox(dc, 7, 6, 10, 8, screen, outline);
        if (closed)
        {
            PxRect(dc, 8, 10, 3, 1, dim);
            PxRect(dc, 13, 10, 3, 1, dim);
        }
        else
        {
            PxRect(dc, 8, 9, 3, 1, cyan);
            PxRect(dc, 13, 9, 3, 1, cyan);
        }
        PxRect(dc, 11, 11, 2, 1, dim);
        PxRect(dc, 8, 12, 1, 1, blush);
        PxRect(dc, 15, 12, 1, 1, blush);
    }

    private static void DrawPixelFlame(DrawingContext dc, int tapL, int tapR, int armLift, bool closed)
    {
        Brush outline = Br("#FF4A1F1C");
        Brush red = Br("#FFF2542D");
        Brush orange = Br("#FFFF8A3D");
        Brush yellow = Br("#FFFFD95A");
        Brush cream = Br("#FFFFF1D6");
        Brush dark = Br("#FF3B1E1E");
        Brush blush = Br("#FFFF8FA3");

        PxBox(dc, 8, 24 - tapL, 3, 2, red, outline);
        PxBox(dc, 13, 24 - tapR, 3, 2, red, outline);
        PxBox(dc, 6, 20 - armLift, 2, 2, orange, outline);
        PxBox(dc, 16, 20 - armLift, 2, 2, orange, outline);
        PxEllipse(dc, 12, 21, 4.5, 3.5, cream, outline);

        PxEllipse(dc, 12, 13, 7, 6, red, outline);
        PxEllipse(dc, 12, 8, 4.5, 5, red, outline);
        PxEllipse(dc, 12, 4.5, 1.8, 2.8, red, outline);
        PxEllipse(dc, 12, 11.5, 5.6, 6.2, red, null);
        PxEllipse(dc, 12, 12.5, 5, 5, orange, null);
        PxEllipse(dc, 12, 13.5, 3.2, 3.2, yellow, null);
        PxEllipse(dc, 12, 14.5, 4, 3, cream, null);

        if (closed)
        {
            PxRect(dc, 9, 14, 2, 1, dark);
            PxRect(dc, 13, 14, 2, 1, dark);
        }
        else
        {
            PxRect(dc, 10, 13, 1, 2, dark);
            PxRect(dc, 13, 13, 1, 2, dark);
        }
        PxRect(dc, 8, 15, 1, 1, blush);
        PxRect(dc, 15, 15, 1, 1, blush);
        PxRect(dc, 11, 16, 2, 1, dark);
    }

    private static void DrawPixelDrop(DrawingContext dc, int tapL, int tapR, int armLift, bool closed)
    {
        Brush outline = Br("#FF1F3F66");
        Brush blue = Br("#FF58B8F5");
        Brush dark = Br("#FF2E7FBF");
        Brush white = Br("#FFE8F7FF");
        Brush eye = Br("#FF1C2B45");
        Brush blush = Br("#FFFF9DB0");

        PxBox(dc, 8, 23 - tapL, 3, 2, dark, outline);
        PxBox(dc, 13, 23 - tapR, 3, 2, dark, outline);
        PxBox(dc, 4, 17 - armLift, 2, 2, blue, outline);
        PxBox(dc, 18, 17 - armLift, 2, 2, blue, outline);

        PxEllipse(dc, 12, 16, 7, 7.5, blue, outline);
        PxEllipse(dc, 12, 12, 5, 5.5, blue, outline);
        PxEllipse(dc, 12, 8, 3, 3.8, blue, outline);
        PxEllipse(dc, 12, 4.8, 1.4, 2.2, blue, outline);
        PxEllipse(dc, 12, 14, 5.5, 7, blue, null);
        PxEllipse(dc, 12, 9, 2.4, 3.4, blue, null);

        PxEllipse(dc, 9.5, 10.5, 1.4, 2.2, white, null);
        PxRect(dc, 9, 8, 1, 1, white);

        if (closed)
        {
            PxRect(dc, 9, 14, 2, 1, eye);
            PxRect(dc, 13, 14, 2, 1, eye);
        }
        else
        {
            PxRect(dc, 10, 13, 1, 2, eye);
            PxRect(dc, 13, 13, 1, 2, eye);
        }
        PxRect(dc, 8, 15, 1, 1, blush);
        PxRect(dc, 15, 15, 1, 1, blush);
        PxRect(dc, 11, 16, 2, 1, eye);
    }

    private static void DrawPixelOwl(DrawingContext dc, int tapL, int tapR, int armLift, bool closed, double lookX)
    {
        Brush outline = Br("#FF4A2A18");
        Brush orange = Br("#FFF58B2E");
        Brush dark = Br("#FFC96A1E");
        Brush belly = Br("#FFFFE6B8");
        Brush white = Br("#FFFFFFFF");
        Brush frame = Br("#FF3B2A22");
        Brush beak = Br("#FFFFC24A");
        Brush blush = Br("#FFFF9B7A");

        PxBox(dc, 8, 24 - tapL, 3, 2, orange, outline);
        PxBox(dc, 13, 24 - tapR, 3, 2, orange, outline);
        PxEllipse(dc, 5, 6, 2, 2.5, orange, outline);
        PxEllipse(dc, 19, 6, 2, 2.5, orange, outline);
        PxEllipse(dc, 4.5, 16 - armLift, 2.5, 5, dark, outline);
        PxEllipse(dc, 19.5, 16 - armLift, 2.5, 5, dark, outline);

        PxEllipse(dc, 12, 14, 8, 9, orange, outline);
        PxEllipse(dc, 12, 18.5, 5, 4.8, belly, null);

        PxEllipse(dc, 8.5, 11.5, 3, 3, white, outline);
        PxEllipse(dc, 15.5, 11.5, 3, 3, white, outline);
        PxRect(dc, 11, 11, 2, 1, frame);
        int shift = lookX > 0.3 ? 1 : lookX < -0.3 ? -1 : 0;
        if (closed)
        {
            PxRect(dc, 7, 12, 3, 1, frame);
            PxRect(dc, 14, 12, 3, 1, frame);
        }
        else
        {
            PxRect(dc, 8 + shift, 11, 1, 2, frame);
            PxRect(dc, 15 + shift, 11, 1, 2, frame);
        }
        PxRect(dc, 11, 14, 2, 2, beak);
        PxRect(dc, 12, 16, 1, 1, dark);
        PxRect(dc, 5, 15, 1, 1, blush);
        PxRect(dc, 18, 15, 1, 1, blush);
    }

    private static void DrawPixelSprout(DrawingContext dc, int tapL, int tapR, int armLift, bool closed)
    {
        Brush outline = Br("#FF6B563A");
        Brush cream = Br("#FFF5E6C8");
        Brush tan = Br("#FFD9BE92");
        Brush green = Br("#FF7FC24A");
        Brush light = Br("#FFA6E06A");
        Brush eye = Br("#FF3A3020");
        Brush blush = Br("#FFFF9DB0");

        PxBox(dc, 8, 24 - tapL, 3, 2, green, outline);
        PxBox(dc, 13, 24 - tapR, 3, 2, green, outline);
        PxBox(dc, 5, 19 - armLift, 2, 2, green, outline);
        PxBox(dc, 17, 19 - armLift, 2, 2, green, outline);
        PxBox(dc, 8, 19, 8, 4, green, outline);

        PxBox(dc, 11, 4, 2, 4, green, outline);
        PxEllipse(dc, 8.5, 4, 3, 2, light, outline);
        PxEllipse(dc, 15.5, 4, 3, 2, light, outline);

        PxEllipse(dc, 12, 13, 7.5, 7.5, cream, outline);
        PxRect(dc, 7, 9, 1, 1, tan);
        PxRect(dc, 16, 10, 1, 1, tan);
        PxRect(dc, 9, 7, 1, 1, tan);

        if (closed)
        {
            PxRect(dc, 8, 14, 2, 1, eye);
            PxRect(dc, 14, 14, 2, 1, eye);
        }
        else
        {
            PxRect(dc, 9, 13, 1, 2, eye);
            PxRect(dc, 14, 13, 1, 2, eye);
        }
        PxRect(dc, 7, 15, 1, 1, blush);
        PxRect(dc, 16, 15, 1, 1, blush);
        PxRect(dc, 11, 16, 2, 1, eye);
    }

    private static void DrawPixelRock(DrawingContext dc, int tapL, int tapR, int armLift, bool closed)
    {
        Brush outline = Br("#FF3E342B");
        Brush gray = Br("#FFA89680");
        Brush light = Br("#FFC9B8A0");
        Brush dark = Br("#FF7D6D5A");
        Brush eye = Br("#FF2E2822");
        Brush blush = Br("#FFD9A08F");
        Brush moss = Br("#FF8FBF5A");

        PxBox(dc, 7, 24 - tapL, 3, 2, dark, outline);
        PxBox(dc, 14, 24 - tapR, 3, 2, dark, outline);
        PxBox(dc, 3, 17 - armLift, 2, 2, gray, outline);
        PxBox(dc, 19, 17 - armLift, 2, 2, gray, outline);

        PxEllipse(dc, 12, 16, 8, 7, gray, outline);
        PxEllipse(dc, 9.5, 12, 5, 4.5, gray, outline);
        PxEllipse(dc, 15.5, 12.5, 4, 4, gray, outline);
        PxEllipse(dc, 12, 15.5, 6.5, 6, gray, null);
        PxEllipse(dc, 9, 11, 2.2, 1.8, light, null);
        PxRect(dc, 7, 13, 2, 1, light);
        PxEllipse(dc, 16, 10.5, 1.8, 1.2, moss, null);

        if (closed)
        {
            PxRect(dc, 8, 16, 2, 1, eye);
            PxRect(dc, 14, 16, 2, 1, eye);
        }
        else
        {
            PxRect(dc, 9, 15, 1, 2, eye);
            PxRect(dc, 14, 15, 1, 2, eye);
        }
        PxRect(dc, 7, 17, 1, 1, blush);
        PxRect(dc, 16, 17, 1, 1, blush);
        PxRect(dc, 11, 18, 2, 1, eye);
    }

    private static void DrawPixelTv(DrawingContext dc, int tapL, int tapR, int armLift, bool closed)
    {
        Brush outline = Br("#FF2B3550");
        Brush frame = Br("#FFD9E2F2");
        Brush frameDark = Br("#FF9AA8C4");
        Brush screen = Br("#FF2D7BFF");
        Brush screenLight = Br("#FF6FB0FF");
        Brush white = Br("#FFFFFFFF");
        Brush body = Br("#FFC9D4E8");
        Brush bodyDark = Br("#FF8E9DBA");
        Brush antenna = Br("#FF4A5A7A");
        Brush yellow = Br("#FFFFD95A");

        PxBox(dc, 11, 1, 2, 3, antenna, outline);
        PxEllipse(dc, 12, 1, 1.2, 1.2, yellow, outline);
        PxBox(dc, 8, 24 - tapL, 3, 2, bodyDark, outline);
        PxBox(dc, 13, 24 - tapR, 3, 2, bodyDark, outline);
        PxBox(dc, 4, 19 - armLift, 2, 3, frame, outline);
        PxBox(dc, 18, 19 - armLift, 2, 3, frame, outline);
        PxBox(dc, 8, 18, 8, 5, body, outline);
        PxRect(dc, 10, 20, 4, 2, bodyDark);

        PxBox(dc, 3, 6, 18, 12, frame, outline);
        PxBox(dc, 5, 8, 14, 8, screen, frameDark);
        PxRect(dc, 6, 9, 2, 1, screenLight);

        if (closed)
        {
            PxRect(dc, 8, 11, 2, 1, white);
            PxRect(dc, 14, 11, 2, 1, white);
        }
        else
        {
            PxRect(dc, 8, 10, 2, 2, white);
            PxRect(dc, 14, 10, 2, 2, white);
        }
        PxRect(dc, 11, 13, 2, 1, white);
    }

    private static void DrawPixelStack(DrawingContext dc, int tapL, int tapR, int armLift, bool closed)
    {
        Brush outline = Br("#FF1B1E30");
        Brush dark = Br("#FF2B2F4A");
        Brush mid = Br("#FF3D4568");
        Brush light = Br("#FF5A6596");
        Brush cyan = Br("#FF6FE7FF");
        Brush dim = Br("#FF2F6F8A");
        Brush accent = Br("#FFFFD95A");

        PxBox(dc, 11, 2, 2, 4, mid, outline);
        PxEllipse(dc, 12, 2, 1.2, 1.2, cyan, outline);
        PxBox(dc, 8, 24 - tapL, 3, 2, mid, outline);
        PxBox(dc, 13, 24 - tapR, 3, 2, mid, outline);
        PxBox(dc, 4, 16 - armLift, 2, 3, dark, outline);
        PxBox(dc, 18, 16 - armLift, 2, 3, dark, outline);

        PxBox(dc, 7, 19, 10, 5, mid, outline);
        PxRect(dc, 10, 21, 4, 1, light);
        PxBox(dc, 8, 14, 8, 5, dark, outline);
        PxRect(dc, 10, 16, 4, 1, mid);
        PxBox(dc, 6, 8, 12, 6, mid, outline);
        PxRect(dc, 8, 10, 8, 3, dark);
        PxRect(dc, 7, 9, 1, 1, accent);
        PxRect(dc, 16, 9, 1, 1, accent);

        if (closed)
        {
            PxRect(dc, 9, 11, 2, 1, dim);
            PxRect(dc, 13, 11, 2, 1, dim);
        }
        else
        {
            PxRect(dc, 9, 11, 2, 1, cyan);
            PxRect(dc, 13, 11, 2, 1, cyan);
        }
    }

    private void DrawFlatPet(DrawingContext dc, double bob)
    {
        FlatLook look = FlatLooks.TryGetValue(_skin, out FlatLook? found) ? found : new FlatLook();
        Pen outline = Pn(look.Outline, 2.2);
        Brush fur = Br(look.Fur);
        Brush belly = Br(look.Belly);

        dc.DrawEllipse(Br("#1F000000"), null, new Point(60, 143), 33, 5);

        DrawFlatTail(dc, look, fur, outline);

        dc.DrawGeometry(fur, outline, EggBody(60, 74, 142, 28));
        dc.DrawEllipse(belly, null, new Point(60, 118), 14, 17);

        // 脚
        Brush foot = look.FootColor != null ? Br(look.FootColor) : fur;
        dc.DrawEllipse(foot, outline, new Point(44, 139), 9, 4.5);
        dc.DrawEllipse(foot, outline, new Point(76, 139), 9, 4.5);

        dc.PushTransform(new TranslateTransform(_lookX * 2.2, _lookY * 1.4 + bob));
        dc.PushTransform(new RotateTransform(_lookX * 5.5, 60, 74));

        DrawFlatEars(dc, look, fur, outline);

        if (look.HeadSpikes)
        {
            Pen spikePen = Pn(look.Outline, 2.0);
            Brush spikeBrush = Br(look.Stripe);
            DrawFlatSpike(dc, new Point(46, 39), new Point(48, 25), new Point(56, 38), spikeBrush, spikePen);
            DrawFlatSpike(dc, new Point(54, 37), new Point(60, 20), new Point(66, 37), spikeBrush, spikePen);
            DrawFlatSpike(dc, new Point(64, 38), new Point(72, 25), new Point(74, 39), spikeBrush, spikePen);
        }

        dc.DrawEllipse(fur, outline, new Point(60, 60), 33, 29);

        // 头顶花纹 / 脸罩 / 腮帮
        if (look.FaceMask != null)
        {
            if (look.Beak != null)
                dc.DrawEllipse(Br(look.FaceMask), null, new Point(60, 63), 22, 20);
            else
                dc.DrawEllipse(Br(look.FaceMask), null, new Point(60, 72), 20, 13);
        }
        if (look.CheekPuff != null)
        {
            Brush puff = Br(look.CheekPuff);
            dc.DrawEllipse(puff, null, new Point(40, 72), 12, 10);
            dc.DrawEllipse(puff, null, new Point(80, 72), 12, 10);
        }
        if (look.HeadPatch != null)
        {
            var headGeo = new EllipseGeometry(new Point(60, 60), 33, 29);
            dc.PushClip(headGeo);
            if (_skin == CatPetSkin.KuroSiamese)
                dc.DrawEllipse(Br(look.HeadPatch), null, new Point(60, 56), 25, 20);
            else if (_skin == CatPetSkin.KuroOrangeWhite)
                dc.DrawEllipse(Br(look.HeadPatch), null, new Point(84, 40), 25, 22);
            else
                dc.DrawEllipse(Br(look.HeadPatch), null, new Point(40, 40), 24, 22);
            dc.Pop();
        }
        if (look.HeadStripes)
        {
            Pen stripePen = Pn(look.Stripe, 4.0);
            dc.DrawLine(stripePen, new Point(54, 35), new Point(53, 45));
            dc.DrawLine(stripePen, new Point(60, 34), new Point(60, 45));
            dc.DrawLine(stripePen, new Point(66, 35), new Point(67, 45));
        }

        // 眼睛
        if (EyesHappy || EyesClosed)
        {
            Pen line = Pn(look.Outline, 2.4);
            DrawClosedEye(dc, 46, 62, line);
            DrawClosedEye(dc, 74, 62, line);
        }
        else
        {
            Brush eye = Br(look.Eye);
            dc.DrawEllipse(eye, null, new Point(46, 62), 4.4, 5.3);
            dc.DrawEllipse(eye, null, new Point(74, 62), 4.4, 5.3);
            if (look.Pupil != null)
            {
                Brush pupil = Br(look.Pupil);
                dc.DrawEllipse(pupil, null, new Point(46 + _lookX * 1.0, 62 + _lookY * 0.9), 1.9, 2.8);
                dc.DrawEllipse(pupil, null, new Point(74 + _lookX * 1.0, 62 + _lookY * 0.9), 1.9, 2.8);
            }
            dc.DrawEllipse(WhiteBrush, null, new Point(47.4 + _lookX * 0.8, 60.4 + _lookY * 0.8), 1.5, 1.5);
            dc.DrawEllipse(WhiteBrush, null, new Point(75.4 + _lookX * 0.8, 60.4 + _lookY * 0.8), 1.5, 1.5);
        }

        Brush blush = Br(look.Blush);
        dc.DrawEllipse(blush, null, new Point(36, 74), 7.5, 5.0);
        dc.DrawEllipse(blush, null, new Point(84, 74), 7.5, 5.0);

        if (look.Beak != null)
        {
            var beak = new StreamGeometry();
            using (StreamGeometryContext ctx = beak.Open())
            {
                ctx.BeginFigure(new Point(60, 63.5), true, true);
                ctx.LineTo(new Point(67, 69), true, false);
                ctx.LineTo(new Point(60, 73), true, false);
                ctx.LineTo(new Point(53, 69), true, false);
            }
            beak.Freeze();
            dc.DrawGeometry(Br(look.Beak), Pn(look.Mouth, 1.4), beak);
        }
        else
        {
            dc.DrawEllipse(Br(look.Nose), null, new Point(60, 68), 3.2, 2.3);
            Pen mouth = Pn(look.Mouth, 1.8);
            dc.DrawGeometry(null, mouth, ArcGeometry(new Point(60, 70), new Point(56.5, 74.5), new Point(53.5, 71.5)));
            dc.DrawGeometry(null, mouth, ArcGeometry(new Point(60, 70), new Point(63.5, 74.5), new Point(66.5, 71.5)));
        }

        if (look.Whiskers)
        {
            Pen whisker = Pn(look.Outline, 1.2);
            dc.DrawLine(whisker, new Point(30, 64), new Point(18, 62));
            dc.DrawLine(whisker, new Point(30, 69), new Point(19, 71));
            dc.DrawLine(whisker, new Point(90, 64), new Point(102, 62));
            dc.DrawLine(whisker, new Point(90, 69), new Point(101, 71));
        }
        dc.Pop();
        dc.Pop();

        DrawFlatKeyboardAndPaws(dc, look, fur, outline);
    }

    private void DrawFlatTail(DrawingContext dc, FlatLook look, Brush fur, Pen outline)
    {
        string tailHex = look.TailColor ?? look.Fur;
        Pen tailOutline = Pn(look.Outline, 10);
        Pen tailFill = Pn(tailHex, 6);
        double sway = Math.Sin(_time * 1.7) * 4.0;

        switch (look.Tail)
        {
            case FlatTailKind.CurlLeft:
            {
                var g = new StreamGeometry();
                using (StreamGeometryContext ctx = g.Open())
                {
                    ctx.BeginFigure(new Point(34, 132), false, false);
                    ctx.QuadraticBezierTo(new Point(16, 130), new Point(17 + sway, 112), true, false);
                    ctx.QuadraticBezierTo(new Point(18 + sway, 100), new Point(28 + sway, 104), true, false);
                }
                g.Freeze();
                dc.DrawGeometry(null, tailOutline, g);
                dc.DrawGeometry(null, tailFill, g);
                break;
            }
            case FlatTailKind.CurlRight:
            {
                var g = new StreamGeometry();
                using (StreamGeometryContext ctx = g.Open())
                {
                    ctx.BeginFigure(new Point(86, 132), false, false);
                    ctx.QuadraticBezierTo(new Point(104, 130), new Point(103 + sway, 112), true, false);
                    ctx.QuadraticBezierTo(new Point(102 + sway, 100), new Point(92 + sway, 104), true, false);
                }
                g.Freeze();
                dc.DrawGeometry(null, tailOutline, g);
                dc.DrawGeometry(null, tailFill, g);
                break;
            }
            case FlatTailKind.Fluffy:
            {
                var g = new StreamGeometry();
                using (StreamGeometryContext ctx = g.Open())
                {
                    ctx.BeginFigure(new Point(84, 126), false, false);
                    ctx.QuadraticBezierTo(new Point(108, 126), new Point(106 + sway, 108), true, false);
                    ctx.QuadraticBezierTo(new Point(105 + sway, 98), new Point(96 + sway, 102), true, false);
                }
                g.Freeze();
                dc.DrawGeometry(null, tailOutline, g);
                dc.DrawGeometry(null, tailFill, g);
                dc.DrawEllipse(Br(look.Belly), outline, new Point(99 + sway, 103), 6.5, 6.5);
                break;
            }
            case FlatTailKind.Round:
                dc.DrawEllipse(fur, outline, new Point(88, 130), 9, 9);
                break;
            case FlatTailKind.Dino:
            {
                var g = new StreamGeometry();
                using (StreamGeometryContext ctx = g.Open())
                {
                    ctx.BeginFigure(new Point(84, 130), false, false);
                    ctx.QuadraticBezierTo(new Point(102, 132), new Point(108 + sway, 118), true, false);
                }
                g.Freeze();
                dc.DrawGeometry(null, tailOutline, g);
                dc.DrawGeometry(null, tailFill, g);
                break;
            }
        }
    }

    private void DrawFlatEars(DrawingContext dc, FlatLook look, Brush fur, Pen outline)
    {
        Brush inner = Br(look.InnerEar);
        switch (look.Ear)
        {
            case FlatEarKind.Cat:
                DrawFlatEar(dc, false, fur, inner, outline);
                DrawFlatEar(dc, true, fur, inner, outline);
                break;
            case FlatEarKind.Bear:
                dc.DrawEllipse(fur, outline, new Point(39, 39), 11, 11);
                dc.DrawEllipse(fur, outline, new Point(81, 39), 11, 11);
                dc.DrawEllipse(inner, null, new Point(39, 39), 6, 6);
                dc.DrawEllipse(inner, null, new Point(81, 39), 6, 6);
                break;
            case FlatEarKind.Rabbit:
                DrawFlatRabbitEar(dc, false, fur, inner, outline);
                DrawFlatRabbitEar(dc, true, fur, inner, outline);
                break;
        }
    }

    private void DrawFlatRabbitEar(DrawingContext dc, bool right, Brush fur, Brush inner, Pen outline)
    {
        double cx = right ? 74 : 46;
        double angle = right ? 9 : -9;
        dc.PushTransform(new RotateTransform(angle, cx, 52));
        dc.DrawEllipse(fur, outline, new Point(cx, 28), 9.5, 23);
        dc.DrawEllipse(inner, null, new Point(cx, 29), 4.8, 15);
        dc.Pop();
    }

    private static void DrawFlatSpike(DrawingContext dc, Point a, Point b, Point c, Brush brush, Pen pen)
    {
        var g = new StreamGeometry();
        using (StreamGeometryContext ctx = g.Open())
        {
            ctx.BeginFigure(a, true, true);
            ctx.LineTo(b, true, false);
            ctx.LineTo(c, true, false);
        }
        g.Freeze();
        dc.DrawGeometry(brush, pen, g);
    }

    private void DrawFlatKeyboardAndPaws(DrawingContext dc, FlatLook look, Brush fur, Pen outline)
    {
        dc.DrawRoundedRectangle(Br("#FF9BAEC6"), Pn("#FF6F819B", 1.8), new Rect(27, 122, 66, 19), 5, 5);
        for (int row = 0; row < 2; row++)
        {
            int cols = row == 0 ? 8 : 7;
            double startX = row == 0 ? 31 : 35;
            for (int col = 0; col < cols; col++)
            {
                dc.DrawRoundedRectangle(Br("#FFC9D4E2"), null,
                    new Rect(startX + col * 7.0, 125.5 + row * 5.6, 5.2, 3.8), 1.4, 1.4);
            }
        }

        Brush pawFill = look.FlapArms ? fur : Br(look.FootColor ?? look.Fur);
        Pen pawOutline = look.FootColor != null && !look.FlapArms ? Pn(look.Outline, 2.0) : outline;
        Pen armFill = look.FlapArms ? Pn(look.Fur, 8) : Pn(look.FootColor ?? look.Fur, 8);
        Pen armOutline = Pn(look.Outline, 11);

        double leftX = 46;
        double leftY = 121 - _pawLeft * 12;
        double rightX = 74;
        double rightY = 121 - _pawRight * 12;
        if (_reach > 0.01)
        {
            if (_reachDir < 0)
            {
                leftX -= _reach * 10;
                leftY -= _reach * 4;
            }
            else
            {
                rightX += _reach * 10;
                rightY -= _reach * 4;
            }
        }
        DrawLimb(dc, new Point(44, 104), new Point(leftX, leftY), pawFill, pawOutline, armFill, armOutline, look.FlapArms);
        DrawLimb(dc, new Point(76, 104), new Point(rightX, rightY), pawFill, pawOutline, armFill, armOutline, look.FlapArms);
    }

    private static BitmapImage? _pixelCatBitmap;

    private static BitmapImage GetPixelCatBitmap()
    {
        if (_pixelCatBitmap != null) return _pixelCatBitmap;
        var image = new BitmapImage();
        image.BeginInit();
        image.UriSource = new Uri("pack://application:,,,/data/pixelcat/cat.png", UriKind.Absolute);
        image.CacheOption = BitmapCacheOption.OnLoad;
        image.EndInit();
        image.Freeze();
        _pixelCatBitmap = image;
        return image;
    }

    private void DrawPixelCat(DrawingContext dc, double width, double height)
    {
        BitmapImage image = GetPixelCatBitmap();
        double bob = Math.Sin(_time * 2.0) * height * 0.018 - _bounce * height * 0.035;
        double dx = _lookX * width * 0.035;
        double dy = _lookY * height * 0.02 + bob;
        if (_keyAge < 0.12) dy += Math.Sin(_time * 40.0) * height * 0.008;
        double px = width / 64.0;

        dc.DrawImage(image, new Rect(dx, dy, width, height));

        if (_keyAge < 0.22 || _pawLeft > 0.05 || _pawRight > 0.05)
        {
            int seed = Math.Abs((_keyLabel ?? "A").GetHashCode());
            int col = seed % 9;
            int row = (seed / 9) % 2;
            double kx = dx + (5 + col * 4.3) * px;
            double ky = dy + (42 + row * 4.0) * px;
            dc.DrawRectangle(Br("#FF7FE3F0"), null, new Rect(kx, ky, 3.2 * px, 2.4 * px));
        }

        if (EyesHappy || EyesClosed)
        {
            Brush ink = Br("#FF2B2B3A");
            if (EyesHappy)
            {
                DrawPixelBlock(dc, ink, dx + 19 * px, dy + 21 * px, px, 1, 1);
                DrawPixelBlock(dc, ink, dx + 20 * px, dy + 20 * px, px, 1, 1);
                DrawPixelBlock(dc, ink, dx + 21 * px, dy + 19 * px, px, 1, 1);
                DrawPixelBlock(dc, ink, dx + 22 * px, dy + 20 * px, px, 1, 1);
                DrawPixelBlock(dc, ink, dx + 23 * px, dy + 21 * px, px, 1, 1);
                DrawPixelBlock(dc, ink, dx + 35 * px, dy + 22 * px, px, 1, 1);
                DrawPixelBlock(dc, ink, dx + 36 * px, dy + 21 * px, px, 1, 1);
                DrawPixelBlock(dc, ink, dx + 37 * px, dy + 20 * px, px, 1, 1);
                DrawPixelBlock(dc, ink, dx + 38 * px, dy + 21 * px, px, 1, 1);
                DrawPixelBlock(dc, ink, dx + 39 * px, dy + 22 * px, px, 1, 1);
            }
            else
            {
                dc.DrawRectangle(ink, null, new Rect(dx + 19 * px, dy + 20 * px, 5 * px, 1.6 * px));
                dc.DrawRectangle(ink, null, new Rect(dx + 35 * px, dy + 21 * px, 5 * px, 1.6 * px));
            }
        }

        if (ShowKeyNames && _keyAge < 1.2 && !string.IsNullOrEmpty(_keyLabel))
            DrawPixelKeyBubble(dc, width, _keyLabel, 1.0 - _keyAge / 1.2, _keyAge);

        if (Paused)
        {
            DrawText(dc, "z", width * 0.78, height * 0.08, 11, ZBrush, 0.9);
            DrawText(dc, "z", width * 0.86, 0, 9, ZBrush, 0.75);
        }
    }

    private static void DrawPixelBlock(DrawingContext dc, Brush brush, double x, double y, double px, int w, int h)
    {
        dc.DrawRectangle(brush, null, new Rect(Math.Round(x), Math.Round(y), px * w, px * h));
    }

    private void DrawPixelKeyBubble(DrawingContext dc, double width, string text, double alpha, double age)
    {
        double ppd = VisualTreeHelper.GetDpi(this).PixelsPerDip;
        double fontSize = Math.Clamp(width * 0.10, 10, 15);
        var formatted = new FormattedText(text, CultureInfo.CurrentUICulture, FlowDirection.LeftToRight,
            UiTypeface, fontSize, WhiteBrush, ppd);
        double w = Math.Max(width * 0.24, formatted.Width + 12);
        double h = fontSize + 8;
        double x = width * 0.5 - w / 2;
        double y = Math.Max(0.5, 2 - age * 3);
        double opacity = Math.Clamp(alpha * 1.6, 0, 1);
        dc.PushOpacity(opacity);
        dc.DrawRectangle(BubbleBrush, new Pen(BubbleBorderBrush, 1.0), new Rect(x, y, w, h));
        dc.DrawText(formatted, new Point(x + (w - formatted.Width) / 2, y + (h - formatted.Height) / 2));
        dc.Pop();
    }

    private void DrawFlatWhiteCat(DrawingContext dc, double bob)
    {
        Pen outline = Pn("#FFBFA28A", 2.2);
        Brush fur = Br("#FFFFF8EF");
        Brush peach = Br("#FFF4C9AC");
        Brush stripe = Br("#FFF2D3B8");
        Brush eye = Br("#FF4B3B33");
        Brush nose = Br("#FFF29AA8");
        Brush blush = Br("#66F4A9A2");
        Pen mouth = Pn("#FFB89B82", 1.8);
        Pen stripePen = Pn("#FFF2D3B8", 4.0);

        dc.DrawEllipse(Br("#1F000000"), null, new Point(60, 143), 33, 5);

        // 尾巴
        double sway = Math.Sin(_time * 1.7) * 4.0;
        var tail = new StreamGeometry();
        using (StreamGeometryContext ctx = tail.Open())
        {
            ctx.BeginFigure(new Point(34, 132), false, false);
            ctx.QuadraticBezierTo(new Point(16, 130), new Point(17 + sway, 112), true, false);
            ctx.QuadraticBezierTo(new Point(18 + sway, 100), new Point(28 + sway, 104), true, false);
        }
        tail.Freeze();
        dc.DrawGeometry(null, Pn("#FFBFA28A", 10), tail);
        dc.DrawGeometry(null, Pn("#FFFFF8EF", 6), tail);

        // 身体
        dc.DrawGeometry(fur, outline, EggBody(60, 74, 142, 28));
        dc.DrawEllipse(Br("#FFFFFCF7"), null, new Point(60, 118), 14, 17);

        // 头部
        dc.PushTransform(new TranslateTransform(_lookX * 2.2, _lookY * 1.4 + bob));
        dc.PushTransform(new RotateTransform(_lookX * 5.5, 60, 74));

        DrawFlatEar(dc, false, fur, peach, outline);
        DrawFlatEar(dc, true, fur, peach, outline);
        dc.DrawEllipse(fur, outline, new Point(60, 60), 33, 29);

        dc.DrawLine(stripePen, new Point(54, 35), new Point(53, 45));
        dc.DrawLine(stripePen, new Point(60, 34), new Point(60, 45));
        dc.DrawLine(stripePen, new Point(66, 35), new Point(67, 45));

        if (EyesHappy || EyesClosed)
        {
            Pen line = Pn("#FF9C7F66", 2.4);
            DrawClosedEye(dc, 46, 62, line);
            DrawClosedEye(dc, 74, 62, line);
        }
        else
        {
            dc.DrawEllipse(eye, null, new Point(46, 62), 4.3, 5.2);
            dc.DrawEllipse(eye, null, new Point(74, 62), 4.3, 5.2);
            dc.DrawEllipse(WhiteBrush, null, new Point(47.4 + _lookX * 0.8, 60.4 + _lookY * 0.8), 1.5, 1.5);
            dc.DrawEllipse(WhiteBrush, null, new Point(75.4 + _lookX * 0.8, 60.4 + _lookY * 0.8), 1.5, 1.5);
        }

        dc.DrawEllipse(blush, null, new Point(36, 74), 7.5, 5.0);
        dc.DrawEllipse(blush, null, new Point(84, 74), 7.5, 5.0);

        dc.DrawEllipse(nose, null, new Point(60, 68), 3.2, 2.3);
        dc.DrawGeometry(null, mouth, ArcGeometry(new Point(60, 70), new Point(56.5, 74.5), new Point(53.5, 71.5)));
        dc.DrawGeometry(null, mouth, ArcGeometry(new Point(60, 70), new Point(63.5, 74.5), new Point(66.5, 71.5)));
        dc.Pop();
        dc.Pop();

        // 键盘
        dc.DrawRoundedRectangle(Br("#FF9BAEC6"), Pn("#FF6F819B", 1.8), new Rect(27, 122, 66, 19), 5, 5);
        for (int row = 0; row < 2; row++)
        {
            int cols = row == 0 ? 8 : 7;
            double startX = row == 0 ? 31 : 35;
            for (int col = 0; col < cols; col++)
            {
                dc.DrawRoundedRectangle(Br("#FFC9D4E2"), null,
                    new Rect(startX + col * 7.0, 125.5 + row * 5.6, 5.2, 3.8), 1.4, 1.4);
            }
        }

        // 爪子
        double leftX = 46;
        double leftY = 121 - _pawLeft * 12;
        double rightX = 74;
        double rightY = 121 - _pawRight * 12;
        if (_reach > 0.01)
        {
            if (_reachDir < 0)
            {
                leftX -= _reach * 10;
                leftY -= _reach * 4;
            }
            else
            {
                rightX += _reach * 10;
                rightY -= _reach * 4;
            }
        }
        DrawLimb(dc, new Point(44, 104), new Point(leftX, leftY), fur, outline,
            Pn("#FFFFF8EF", 8), Pn("#FFBFA28A", 11), false);
        DrawLimb(dc, new Point(76, 104), new Point(rightX, rightY), fur, outline,
            Pn("#FFFFF8EF", 8), Pn("#FFBFA28A", 11), false);
    }

    private void DrawFlatEar(DrawingContext dc, bool right, Brush fur, Brush inner, Pen outline)
    {
        if (right) dc.PushTransform(new ScaleTransform(-1, 1, 60, 0));
        var ear = new StreamGeometry();
        using (StreamGeometryContext ctx = ear.Open())
        {
            ctx.BeginFigure(new Point(34, 48), true, true);
            ctx.QuadraticBezierTo(new Point(30, 30), new Point(34, 21), true, false);
            ctx.QuadraticBezierTo(new Point(48, 26), new Point(56, 42), true, false);
        }
        ear.Freeze();
        dc.DrawGeometry(fur, outline, ear);

        var innerGeo = new StreamGeometry();
        using (StreamGeometryContext ctx = innerGeo.Open())
        {
            ctx.BeginFigure(new Point(38, 43), true, true);
            ctx.QuadraticBezierTo(new Point(36, 33), new Point(38, 28), true, false);
            ctx.QuadraticBezierTo(new Point(46, 31), new Point(50, 41), true, false);
        }
        innerGeo.Freeze();
        dc.DrawGeometry(inner, null, innerGeo);
        if (right) dc.Pop();
    }

    private void DrawWhiteCat(DrawingContext dc, double bob)
    {
        dc.DrawEllipse(ShadowBrush, null, new Point(60, 143), 33, 5);

        double sway = Math.Sin(_time * 1.7) * 6.0;
        var tail = new StreamGeometry();
        using (StreamGeometryContext ctx = tail.Open())
        {
            ctx.BeginFigure(new Point(79, 129), false, false);
            ctx.QuadraticBezierTo(new Point(102, 126), new Point(102 + sway, 102), true, false);
            ctx.QuadraticBezierTo(new Point(102 + sway * 0.6, 90), new Point(93 + sway * 0.4, 93), true, false);
        }
        tail.Freeze();
        dc.DrawGeometry(null, CatTailOuter, tail);
        dc.DrawGeometry(null, CatTailInner, tail);

        dc.DrawGeometry(CatFur, CatOutline, EggBody(60, 86, 142, 24));
        dc.DrawEllipse(CatCream, null, new Point(60, 122), 14, 16);
        dc.DrawEllipse(CatFur, CatOutline, new Point(44, 139), 9, 4.5);
        dc.DrawEllipse(CatFur, CatOutline, new Point(76, 139), 9, 4.5);

        dc.PushTransform(new TranslateTransform(_lookX * 2.6, _lookY * 1.6 + bob));
        dc.PushTransform(new RotateTransform(_lookX * 6.0, 60, 76));

        DrawEar(dc, new Point(38, 46), new Point(39, 19), new Point(58, 39), CatFur, CatPink, CatOutline);
        DrawEar(dc, new Point(82, 46), new Point(81, 19), new Point(62, 39), CatFur, CatPink, CatOutline);
        dc.DrawEllipse(CatFur, CatOutline, new Point(60, 59), 32, 29);
        dc.DrawLine(CatStripe, new Point(56, 35), new Point(54, 42));
        dc.DrawLine(CatStripe, new Point(64, 35), new Point(66, 42));
        dc.DrawLine(CatStripe, new Point(60, 34), new Point(60, 42));

        if (EyesHappy || EyesClosed)
        {
            DrawClosedEye(dc, 48, 60, CatEyeLine);
            DrawClosedEye(dc, 72, 60, CatEyeLine);
        }
        else
        {
            DrawIrisEye(dc, 48, 60, CatIris, CatIrisDark, CatEyeLine);
            DrawIrisEye(dc, 72, 60, CatIris, CatIrisDark, CatEyeLine);
        }

        DrawNoseAndMouth(dc, CatPink, CatMouth, 68, 72);
        dc.DrawLine(CatWhisker, new Point(36, 66), new Point(19, 63));
        dc.DrawLine(CatWhisker, new Point(36, 70), new Point(20, 73));
        dc.DrawLine(CatWhisker, new Point(84, 66), new Point(101, 63));
        dc.DrawLine(CatWhisker, new Point(84, 70), new Point(100, 73));
        DrawBlush(dc, 71);
        dc.Pop();
        dc.Pop();

        DrawKeyboardAndPaws(dc, CatFur, CatOutline, CatArm, CatArmOutline, 118, false);
    }

    private void DrawRabbit(DrawingContext dc, double bob)
    {
        dc.DrawEllipse(ShadowBrush, null, new Point(60, 143), 33, 5);
        dc.DrawEllipse(RbFur, RbOutline, new Point(87, 130), 8.5, 8.5);

        dc.DrawGeometry(RbFur, RbOutline, EggBody(60, 88, 142, 23));
        dc.DrawEllipse(RbCream, null, new Point(60, 122), 13, 15);
        dc.DrawEllipse(RbFur, RbOutline, new Point(44, 139), 9, 4.5);
        dc.DrawEllipse(RbFur, RbOutline, new Point(76, 139), 9, 4.5);

        dc.PushTransform(new TranslateTransform(_lookX * 2.6, _lookY * 1.6 + bob));
        dc.PushTransform(new RotateTransform(_lookX * 6.0, 60, 76));
        DrawRabbitEar(dc, false);
        DrawRabbitEar(dc, true);
        dc.DrawEllipse(RbFur, RbOutline, new Point(60, 60), 31, 28);

        if (EyesHappy || EyesClosed)
        {
            DrawClosedEye(dc, 48, 61, RbEyeLine);
            DrawClosedEye(dc, 72, 61, RbEyeLine);
        }
        else
        {
            DrawGlossyEye(dc, 48, 61, RbEye, RbEyeLine);
            DrawGlossyEye(dc, 72, 61, RbEye, RbEyeLine);
        }

        dc.DrawEllipse(RbPink, RbMouth, new Point(60, 69), 3.0, 2.3);
        DrawMouthW(dc, RbMouth, 72);
        DrawBlush(dc, 72);
        dc.Pop();
        dc.Pop();

        DrawKeyboardAndPaws(dc, RbFur, RbOutline, RbArm, RbArmOutline, 118, false);
    }

    private void DrawRabbitEar(DrawingContext dc, bool right)
    {
        if (right) dc.PushTransform(new ScaleTransform(-1, 1, 60, 0));
        double sway = Math.Sin(_time * 1.6) * 1.8 - _bounce * 1.5;
        var ear = new StreamGeometry();
        using (StreamGeometryContext ctx = ear.Open())
        {
            ctx.BeginFigure(new Point(44, 46), true, true);
            ctx.BezierTo(new Point(36, 34), new Point(34 + sway, 12), new Point(44 + sway, 6), true, false);
            ctx.BezierTo(new Point(53 + sway, 4), new Point(56, 28), new Point(54, 44), true, false);
        }
        ear.Freeze();
        dc.DrawGeometry(RbFur, RbOutline, ear);

        var inner = new StreamGeometry();
        using (StreamGeometryContext ctx = inner.Open())
        {
            ctx.BeginFigure(new Point(46, 40), true, true);
            ctx.BezierTo(new Point(41, 32), new Point(40 + sway, 17), new Point(46 + sway, 12), true, false);
            ctx.BezierTo(new Point(51 + sway, 11), new Point(52, 29), new Point(51, 40), true, false);
        }
        inner.Freeze();
        dc.DrawGeometry(RbPink, null, inner);
        if (right) dc.Pop();
    }

    private void DrawShiba(DrawingContext dc, double bob)
    {
        dc.DrawEllipse(ShadowBrush, null, new Point(60, 143), 33, 5);

        var tail = new StreamGeometry();
        using (StreamGeometryContext ctx = tail.Open())
        {
            ctx.BeginFigure(new Point(79, 129), false, false);
            ctx.BezierTo(new Point(101, 126), new Point(108, 110), new Point(102, 97), true, false);
            ctx.BezierTo(new Point(99, 91), new Point(91, 93), new Point(93, 100), true, false);
        }
        tail.Freeze();
        dc.DrawGeometry(null, ShTailOuter, tail);
        dc.DrawGeometry(null, ShTailInner, tail);

        dc.DrawGeometry(ShFur, ShOutline, EggBody(60, 86, 142, 24));
        dc.DrawEllipse(ShCream, null, new Point(60, 122), 14, 16);
        dc.DrawEllipse(ShFur, ShOutline, new Point(44, 139), 9, 4.5);
        dc.DrawEllipse(ShFur, ShOutline, new Point(76, 139), 9, 4.5);

        dc.PushTransform(new TranslateTransform(_lookX * 2.6, _lookY * 1.6 + bob));
        dc.PushTransform(new RotateTransform(_lookX * 6.0, 60, 76));

        DrawShibaEar(dc, false);
        DrawShibaEar(dc, true);
        dc.DrawEllipse(ShFur, ShOutline, new Point(60, 59), 32, 29);
        dc.DrawEllipse(ShCream, null, new Point(60, 72), 19, 13);
        dc.DrawEllipse(ShCream, null, new Point(43, 68), 9, 8);
        dc.DrawEllipse(ShCream, null, new Point(77, 68), 9, 8);
        dc.DrawEllipse(ShCream, null, new Point(45, 47), 3.8, 2.4);
        dc.DrawEllipse(ShCream, null, new Point(75, 47), 3.8, 2.4);

        if (EyesHappy || EyesClosed)
        {
            DrawClosedEye(dc, 48, 60, ShEyeLine);
            DrawClosedEye(dc, 72, 60, ShEyeLine);
        }
        else
        {
            DrawGlossyEye(dc, 48, 60, ShEye, ShEyeLine);
            DrawGlossyEye(dc, 72, 60, ShEye, ShEyeLine);
        }

        dc.DrawEllipse(ShNose, null, new Point(60, 67), 3.2, 2.4);
        DrawMouthW(dc, ShMouth, 70);
        dc.DrawEllipse(ShTongue, null, new Point(60, 75.5), 3.0, 2.0);
        DrawBlush(dc, 71);
        dc.Pop();
        dc.Pop();

        DrawKeyboardAndPaws(dc, ShFur, ShOutline, ShArm, ShArmOutline, 118, false);
    }

    private void DrawShibaEar(DrawingContext dc, bool right)
    {
        if (right) dc.PushTransform(new ScaleTransform(-1, 1, 60, 0));
        var ear = new StreamGeometry();
        using (StreamGeometryContext ctx = ear.Open())
        {
            ctx.BeginFigure(new Point(38, 46), true, true);
            ctx.LineTo(new Point(36, 20), true, false);
            ctx.LineTo(new Point(57, 39), true, false);
        }
        ear.Freeze();
        dc.DrawGeometry(ShFur, ShOutline, ear);

        var inner = new StreamGeometry();
        using (StreamGeometryContext ctx = inner.Open())
        {
            ctx.BeginFigure(new Point(42, 41), true, true);
            ctx.LineTo(new Point(40, 26), true, false);
            ctx.LineTo(new Point(51, 38), true, false);
        }
        inner.Freeze();
        dc.DrawGeometry(ShCream, null, inner);
        if (right) dc.Pop();
    }

    private void DrawFox(DrawingContext dc, double bob)
    {
        dc.DrawEllipse(ShadowBrush, null, new Point(60, 143), 33, 5);

        var tail = new StreamGeometry();
        using (StreamGeometryContext ctx = tail.Open())
        {
            ctx.BeginFigure(new Point(75, 130), true, true);
            ctx.BezierTo(new Point(95, 134), new Point(112, 120), new Point(108, 96), true, false);
            ctx.BezierTo(new Point(104, 104), new Point(93, 105), new Point(85, 111), true, false);
            ctx.BezierTo(new Point(80, 115), new Point(75, 122), new Point(75, 130), true, false);
        }
        tail.Freeze();
        dc.DrawGeometry(FoFur, FoOutline, tail);
        dc.DrawEllipse(FoCream, null, new Point(105, 99), 6.5, 9.5);

        dc.DrawGeometry(FoFur, FoOutline, EggBody(60, 86, 142, 24));
        dc.DrawEllipse(FoCream, null, new Point(60, 122), 13, 15);
        dc.DrawEllipse(FoFur, FoOutline, new Point(44, 139), 9, 4.5);
        dc.DrawEllipse(FoFur, FoOutline, new Point(76, 139), 9, 4.5);

        dc.PushTransform(new TranslateTransform(_lookX * 2.6, _lookY * 1.6 + bob));
        dc.PushTransform(new RotateTransform(_lookX * 6.0, 60, 76));

        DrawFoxEar(dc, false);
        DrawFoxEar(dc, true);
        dc.DrawEllipse(FoFur, FoOutline, new Point(60, 59), 32, 28);
        dc.DrawEllipse(FoCream, null, new Point(60, 72), 20, 12);
        dc.DrawEllipse(FoCream, null, new Point(43, 68), 9, 8);
        dc.DrawEllipse(FoCream, null, new Point(77, 68), 9, 8);

        if (EyesHappy || EyesClosed)
        {
            DrawClosedEye(dc, 48, 60, FoEyeLine);
            DrawClosedEye(dc, 72, 60, FoEyeLine);
        }
        else
        {
            DrawGlossyEye(dc, 48, 60, FoEye, FoEyeLine);
            DrawGlossyEye(dc, 72, 60, FoEye, FoEyeLine);
        }

        dc.DrawEllipse(FoNose, null, new Point(60, 67), 2.9, 2.2);
        DrawMouthW(dc, FoMouth, 70);
        DrawBlush(dc, 71);
        dc.Pop();
        dc.Pop();

        DrawKeyboardAndPaws(dc, FoFur, FoOutline, FoArm, FoArmOutline, 118, false);
    }

    private void DrawFoxEar(DrawingContext dc, bool right)
    {
        if (right) dc.PushTransform(new ScaleTransform(-1, 1, 60, 0));
        var ear = new StreamGeometry();
        using (StreamGeometryContext ctx = ear.Open())
        {
            ctx.BeginFigure(new Point(37, 47), true, true);
            ctx.LineTo(new Point(32, 17), true, false);
            ctx.LineTo(new Point(57, 39), true, false);
        }
        ear.Freeze();
        dc.DrawGeometry(FoFur, FoOutline, ear);

        var inner = new StreamGeometry();
        using (StreamGeometryContext ctx = inner.Open())
        {
            ctx.BeginFigure(new Point(41, 42), true, true);
            ctx.LineTo(new Point(38, 25), true, false);
            ctx.LineTo(new Point(52, 38), true, false);
        }
        inner.Freeze();
        dc.DrawGeometry(FoCream, null, inner);
        if (right) dc.Pop();
    }

    private void DrawRedPanda(DrawingContext dc, double bob)
    {
        dc.DrawEllipse(ShadowBrush, null, new Point(60, 143), 33, 5);

        var tail = new StreamGeometry();
        using (StreamGeometryContext ctx = tail.Open())
        {
            ctx.BeginFigure(new Point(79, 130), false, false);
            ctx.BezierTo(new Point(105, 127), new Point(108, 106), new Point(99, 93), true, false);
        }
        tail.Freeze();
        dc.DrawGeometry(null, RpTailOuter, tail);
        dc.DrawGeometry(null, RpTailInner, tail);
        dc.DrawLine(RpTailRing, new Point(93, 121), new Point(102, 114));
        dc.DrawLine(RpTailRing, new Point(97, 107), new Point(106, 100));

        dc.DrawGeometry(RpFur, RpOutline, EggBody(60, 86, 142, 24));
        dc.DrawEllipse(RpDark, null, new Point(60, 134), 23, 9);
        dc.DrawEllipse(RpCream, null, new Point(60, 121), 14, 16);
        dc.DrawEllipse(RpDark, RpOutline, new Point(44, 139), 9, 4.5);
        dc.DrawEllipse(RpDark, RpOutline, new Point(76, 139), 9, 4.5);

        dc.PushTransform(new TranslateTransform(_lookX * 2.6, _lookY * 1.6 + bob));
        dc.PushTransform(new RotateTransform(_lookX * 6.0, 60, 76));

        DrawRedPandaEar(dc, false);
        DrawRedPandaEar(dc, true);
        dc.DrawEllipse(RpFur, RpOutline, new Point(60, 59), 32, 29);
        dc.DrawEllipse(RpCream, null, new Point(60, 72), 19, 12);
        dc.DrawEllipse(RpCream, null, new Point(42, 68), 8, 7);
        dc.DrawEllipse(RpCream, null, new Point(78, 68), 8, 7);
        dc.DrawEllipse(RpCream, null, new Point(46, 47), 3.8, 2.5);
        dc.DrawEllipse(RpCream, null, new Point(74, 47), 3.8, 2.5);

        if (EyesHappy || EyesClosed)
        {
            DrawClosedEye(dc, 48, 60, RpEyeLine);
            DrawClosedEye(dc, 72, 60, RpEyeLine);
        }
        else
        {
            DrawGlossyEye(dc, 48, 60, RpEye, RpEyeLine);
            DrawGlossyEye(dc, 72, 60, RpEye, RpEyeLine);
        }

        dc.DrawEllipse(RpDark, null, new Point(60, 67), 3.1, 2.3);
        DrawMouthW(dc, RpMouth, 70);
        dc.Pop();
        dc.Pop();

        DrawKeyboardAndPaws(dc, RpFur, RpOutline, RpArm, RpArmOutline, 118, false);
    }

    private void DrawRedPandaEar(DrawingContext dc, bool right)
    {
        if (right) dc.PushTransform(new ScaleTransform(-1, 1, 60, 0));
        var ear = new StreamGeometry();
        using (StreamGeometryContext ctx = ear.Open())
        {
            ctx.BeginFigure(new Point(38, 46), true, true);
            ctx.LineTo(new Point(35, 18), true, false);
            ctx.LineTo(new Point(57, 39), true, false);
        }
        ear.Freeze();
        dc.DrawGeometry(RpFur, RpOutline, ear);

        var inner = new StreamGeometry();
        using (StreamGeometryContext ctx = inner.Open())
        {
            ctx.BeginFigure(new Point(41, 41), true, true);
            ctx.LineTo(new Point(39, 24), true, false);
            ctx.LineTo(new Point(52, 37), true, false);
        }
        inner.Freeze();
        dc.DrawGeometry(RpCream, null, inner);
        if (right) dc.Pop();
    }

    private void DrawPenguin(DrawingContext dc, double bob)
    {
        dc.DrawEllipse(ShadowBrush, null, new Point(60, 143), 33, 5);

        var tail = new StreamGeometry();
        using (StreamGeometryContext ctx = tail.Open())
        {
            ctx.BeginFigure(new Point(82, 134), true, true);
            ctx.LineTo(new Point(95, 139), true, false);
            ctx.LineTo(new Point(87, 126), true, false);
        }
        tail.Freeze();
        dc.DrawGeometry(PgDark, PgOutline, tail);

        dc.DrawGeometry(PgDark, PgOutline, EggBody(60, 82, 142, 26));
        dc.DrawEllipse(PgWhite, null, new Point(60, 118), 20, 21);
        dc.DrawEllipse(PgOrange, PgOutline, new Point(44, 140), 9, 4.5);
        dc.DrawEllipse(PgOrange, PgOutline, new Point(76, 140), 9, 4.5);

        dc.PushTransform(new TranslateTransform(_lookX * 2.6, _lookY * 1.6 + bob));
        dc.PushTransform(new RotateTransform(_lookX * 6.0, 60, 76));

        dc.DrawEllipse(PgDark, PgOutline, new Point(60, 58), 30, 27);
        dc.DrawEllipse(PgWhite, null, new Point(51, 61), 12.5, 13.5);
        dc.DrawEllipse(PgWhite, null, new Point(69, 61), 12.5, 13.5);

        if (EyesHappy || EyesClosed)
        {
            DrawClosedEye(dc, 50, 58, PgEyeLine);
            DrawClosedEye(dc, 70, 58, PgEyeLine);
        }
        else
        {
            DrawGlossyEye(dc, 50, 58, PgEye, null, 4.2, 4.8);
            DrawGlossyEye(dc, 70, 58, PgEye, null, 4.2, 4.8);
        }

        var beak = new StreamGeometry();
        using (StreamGeometryContext ctx = beak.Open())
        {
            ctx.BeginFigure(new Point(55, 67), true, true);
            ctx.LineTo(new Point(65, 67), true, false);
            ctx.LineTo(new Point(60, 75), true, false);
        }
        beak.Freeze();
        dc.DrawGeometry(PgOrange, PgOutline, beak);
        dc.DrawEllipse(PgCheek, null, new Point(41, 68), 5, 3.2);
        dc.DrawEllipse(PgCheek, null, new Point(79, 68), 5, 3.2);
        dc.Pop();
        dc.Pop();

        DrawKeyboardAndPaws(dc, PgDark, PgOutline, PgArm, PgArmOutline, 114, true);
    }

    private void DrawDino(DrawingContext dc, double bob)
    {
        dc.DrawEllipse(ShadowBrush, null, new Point(60, 143), 33, 5);

        var tail = new StreamGeometry();
        using (StreamGeometryContext ctx = tail.Open())
        {
            ctx.BeginFigure(new Point(78, 130), false, false);
            ctx.BezierTo(new Point(100, 136), new Point(113, 130), new Point(113, 113), true, false);
        }
        tail.Freeze();
        dc.DrawGeometry(null, DiArmOutline, tail);
        dc.DrawGeometry(null, DiArm, tail);

        DrawSpike(dc, new Point(37, 103), new Point(27, 100), new Point(37, 111));
        DrawSpike(dc, new Point(37, 117), new Point(28, 116), new Point(38, 125));

        dc.DrawGeometry(DiFur, DiOutline, EggBody(60, 86, 142, 24));
        dc.DrawEllipse(DiCream, null, new Point(60, 122), 14, 16);
        dc.DrawEllipse(DiFur, DiOutline, new Point(44, 139), 9, 4.5);
        dc.DrawEllipse(DiFur, DiOutline, new Point(76, 139), 9, 4.5);

        dc.PushTransform(new TranslateTransform(_lookX * 2.6, _lookY * 1.6 + bob));
        dc.PushTransform(new RotateTransform(_lookX * 6.0, 60, 76));

        DrawSpike(dc, new Point(48, 38), new Point(52, 23), new Point(57, 38));
        DrawSpike(dc, new Point(55, 34), new Point(60, 18), new Point(65, 34));
        DrawSpike(dc, new Point(63, 38), new Point(68, 24), new Point(72, 38));

        dc.DrawEllipse(DiFur, DiOutline, new Point(60, 59), 32, 28);

        if (EyesHappy || EyesClosed)
        {
            DrawClosedEye(dc, 48, 60, DiEyeLine);
            DrawClosedEye(dc, 72, 60, DiEyeLine);
        }
        else
        {
            DrawGlossyEye(dc, 48, 60, DiEye, DiEyeLine);
            DrawGlossyEye(dc, 72, 60, DiEye, DiEyeLine);
        }

        dc.DrawEllipse(DiEye, null, new Point(56, 68), 1.3, 1.1);
        dc.DrawEllipse(DiEye, null, new Point(64, 68), 1.3, 1.1);
        dc.DrawGeometry(null, DiMouth, ArcGeometry(new Point(53, 72), new Point(60, 78), new Point(67, 72)));
        DrawBlush(dc, 71);
        dc.Pop();
        dc.Pop();

        DrawKeyboardAndPaws(dc, DiFur, DiOutline, DiArm, DiArmOutline, 118, false);
    }

    private void DrawSpike(DrawingContext dc, Point a, Point b, Point c)
    {
        var spike = new StreamGeometry();
        using (StreamGeometryContext ctx = spike.Open())
        {
            ctx.BeginFigure(a, true, true);
            ctx.LineTo(b, true, false);
            ctx.LineTo(c, true, false);
        }
        spike.Freeze();
        dc.DrawGeometry(DiSpike, DiOutline, spike);
    }

    private void DrawHamster(DrawingContext dc, double bob)
    {
        dc.DrawEllipse(ShadowBrush, null, new Point(60, 143), 33, 5);
        dc.DrawEllipse(HmFur, HmOutline, new Point(88, 129), 5, 4);

        dc.DrawEllipse(HmFur, HmOutline, new Point(60, 118), 30, 26);
        dc.DrawEllipse(HmCream, null, new Point(60, 123), 19, 19);
        dc.DrawEllipse(HmFur, HmOutline, new Point(43, 140), 9, 4.3);
        dc.DrawEllipse(HmFur, HmOutline, new Point(77, 140), 9, 4.3);

        dc.PushTransform(new TranslateTransform(_lookX * 2.6, _lookY * 1.6 + bob));
        dc.PushTransform(new RotateTransform(_lookX * 6.0, 60, 76));

        dc.DrawEllipse(HmFur, HmOutline, new Point(41, 43), 8.5, 8.5);
        dc.DrawEllipse(HmFur, HmOutline, new Point(79, 43), 8.5, 8.5);
        dc.DrawEllipse(HmPink, null, new Point(41, 43), 4.8, 4.8);
        dc.DrawEllipse(HmPink, null, new Point(79, 43), 4.8, 4.8);
        dc.DrawEllipse(HmFur, HmOutline, new Point(60, 62), 31, 28);
        dc.DrawEllipse(HmCream, null, new Point(45, 72), 14, 11);
        dc.DrawEllipse(HmCream, null, new Point(75, 72), 14, 11);

        if (EyesHappy || EyesClosed)
        {
            DrawClosedEye(dc, 48, 60, HmEyeLine);
            DrawClosedEye(dc, 72, 60, HmEyeLine);
        }
        else
        {
            DrawGlossyEye(dc, 48, 60, HmEye, HmEyeLine);
            DrawGlossyEye(dc, 72, 60, HmEye, HmEyeLine);
        }

        dc.DrawEllipse(HmPink, HmMouth, new Point(60, 67), 2.7, 2.1);
        DrawMouthW(dc, HmMouth, 70);
        DrawBlush(dc, 73);
        dc.Pop();
        dc.Pop();

        DrawKeyboardAndPaws(dc, HmFur, HmOutline, HmArm, HmArmOutline, 118, false);
    }

    private void DrawKeyboardAndPaws(DrawingContext dc, Brush fur, Pen outline, Pen arm, Pen armOutline, double shoulderY, bool flipper)
    {
        var keyboardRect = new Rect(36, 130, 48, 12);
        dc.DrawRoundedRectangle(KeyboardBrush, KeyOutlinePen, keyboardRect, 3.5, 3.5);
        for (int row = 0; row < 2; row++)
        {
            int cols = row == 0 ? 7 : 6;
            double startX = row == 0 ? 38.5 : 41.5;
            for (int col = 0; col < cols; col++)
            {
                dc.DrawRoundedRectangle(KeyBrush, null,
                    new Rect(startX + col * 5.6, 132.0 + row * 4.2, 4.2, 2.9), 1, 1);
            }
        }

        double leftX = 46;
        double leftY = 132 - _pawLeft * 14;
        double rightX = 74;
        double rightY = 132 - _pawRight * 14;
        if (_reach > 0.01)
        {
            if (_reachDir < 0)
            {
                leftX -= _reach * 12;
                leftY -= _reach * 5;
            }
            else
            {
                rightX += _reach * 12;
                rightY -= _reach * 5;
            }
        }

        DrawLimb(dc, new Point(45, shoulderY), new Point(leftX, leftY), fur, outline, arm, armOutline, flipper);
        DrawLimb(dc, new Point(75, shoulderY), new Point(rightX, rightY), fur, outline, arm, armOutline, flipper);
    }

    private void DrawLimb(DrawingContext dc, Point shoulder, Point paw, Brush fur, Pen outline, Pen arm, Pen armOutline, bool flipper)
    {
        dc.DrawLine(armOutline, shoulder, paw);
        dc.DrawLine(arm, shoulder, paw);
        if (flipper)
        {
            dc.DrawEllipse(fur, outline, paw, 6.8, 8.8);
            return;
        }

        dc.DrawEllipse(fur, outline, paw, 7.2, 5.8);
        var toe = new Pen(outline.Brush, 1.2)
        {
            StartLineCap = PenLineCap.Round,
            EndLineCap = PenLineCap.Round,
        };
        dc.DrawLine(toe, new Point(paw.X - 2.2, paw.Y + 1.0), new Point(paw.X - 2.2, paw.Y + 3.4));
        dc.DrawLine(toe, new Point(paw.X + 2.2, paw.Y + 1.0), new Point(paw.X + 2.2, paw.Y + 3.4));
    }

    private bool EyesClosed => Paused || _yawnAge > 0 || _dozeAge > 0 || (_blinkClock % 3.8 > 3.64);

    private bool EyesHappy => _petAge > 0 || _feedAge > 0.6;

    private void DrawIrisEye(DrawingContext dc, double cx, double cy, Brush iris, Brush irisDark, Pen line, double rx = 5.2, double ry = 6.0)
    {
        dc.DrawEllipse(iris, line, new Point(cx, cy), rx, ry);
        dc.DrawEllipse(irisDark, null, new Point(cx, cy - ry * 0.35), rx * 0.82, ry * 0.42);
        dc.DrawEllipse(PupilBrush, null, new Point(cx + _lookX * 1.4, cy + _lookY * 1.2), rx * 0.46, ry * 0.62);
        dc.DrawEllipse(WhiteBrush, null, new Point(cx - 1.8 + _lookX * 1.4, cy - 2.3 + _lookY * 1.2), 2.0, 2.0);
        dc.DrawEllipse(WhiteBrush, null, new Point(cx + 1.7 + _lookX * 1.4, cy + 1.7 + _lookY * 1.2), 0.9, 0.9);
    }

    private void DrawGlossyEye(DrawingContext dc, double cx, double cy, Brush eye, Pen? eyeLine, double rx = 5.0, double ry = 5.7)
    {
        dc.DrawEllipse(eye, eyeLine, new Point(cx, cy), rx, ry);
        dc.DrawEllipse(WhiteBrush, null, new Point(cx - 1.7 + _lookX * 1.2, cy - 2.1 + _lookY * 1.1), 1.9, 1.9);
        dc.DrawEllipse(WhiteBrush, null, new Point(cx + 1.6 + _lookX * 1.2, cy + 1.6 + _lookY * 1.1), 0.85, 0.85);
    }

    private void DrawClosedEye(DrawingContext dc, double cx, double cy, Pen pen)
    {
        if (EyesHappy)
        {
            dc.DrawGeometry(null, pen, ArcGeometry(new Point(cx - 5.2, cy + 2.4), new Point(cx, cy - 4.4), new Point(cx + 5.2, cy + 2.4)));
            return;
        }
        dc.DrawGeometry(null, pen, ArcGeometry(new Point(cx - 5.2, cy), new Point(cx, cy + 4.2), new Point(cx + 5.2, cy)));
    }

    private void DrawBlush(DrawingContext dc, double y)
    {
        dc.DrawEllipse(BlushBrush, null, new Point(38, y), 5.5, 3.4);
        dc.DrawEllipse(BlushBrush, null, new Point(82, y), 5.5, 3.4);
    }

    private void DrawNoseAndMouth(DrawingContext dc, Brush noseBrush, Pen mouthPen, double noseY, double mouthY)
    {
        var nose = new StreamGeometry();
        using (StreamGeometryContext ctx = nose.Open())
        {
            ctx.BeginFigure(new Point(57, noseY), true, true);
            ctx.LineTo(new Point(63, noseY), true, false);
            ctx.LineTo(new Point(60, noseY + 3.4), true, false);
        }
        nose.Freeze();
        dc.DrawGeometry(noseBrush, mouthPen, nose);
        dc.DrawGeometry(null, mouthPen, ArcGeometry(new Point(60, mouthY), new Point(56, mouthY + 3.6), new Point(52, mouthY)));
        dc.DrawGeometry(null, mouthPen, ArcGeometry(new Point(60, mouthY), new Point(64, mouthY + 3.6), new Point(68, mouthY)));
    }

    private void DrawMouthW(DrawingContext dc, Pen pen, double topY)
    {
        dc.DrawGeometry(null, pen, ArcGeometry(new Point(60, topY), new Point(56.5, topY + 4.2), new Point(53, topY + 0.6)));
        dc.DrawGeometry(null, pen, ArcGeometry(new Point(60, topY), new Point(63.5, topY + 4.2), new Point(67, topY + 0.6)));
    }

    private void DrawEar(DrawingContext dc, Point left, Point top, Point right, Brush fur, Brush innerBrush, Pen outline)
    {
        var ear = new StreamGeometry();
        using (StreamGeometryContext ctx = ear.Open())
        {
            ctx.BeginFigure(left, true, true);
            ctx.LineTo(top, true, false);
            ctx.LineTo(right, true, false);
        }
        ear.Freeze();
        dc.DrawGeometry(fur, outline, ear);

        var inner = new StreamGeometry();
        double midX = (left.X + right.X) * 0.5;
        using (StreamGeometryContext ctx = inner.Open())
        {
            ctx.BeginFigure(new Point(midX - 4.2, left.Y - 5), true, true);
            ctx.LineTo(new Point((midX + top.X) * 0.5, top.Y + 9), true, false);
            ctx.LineTo(new Point(midX + 4.2, left.Y - 5), true, false);
        }
        inner.Freeze();
        dc.DrawGeometry(innerBrush, null, inner);
    }

    private static StreamGeometry EggBody(double cx, double topY, double bottomY, double halfW)
    {
        double height = bottomY - topY;
        var g = new StreamGeometry();
        using (StreamGeometryContext ctx = g.Open())
        {
            ctx.BeginFigure(new Point(cx, topY), true, true);
            ctx.BezierTo(new Point(cx - halfW * 0.78, topY + 3), new Point(cx - halfW, topY + height * 0.45), new Point(cx - halfW, topY + height * 0.72), true, false);
            ctx.BezierTo(new Point(cx - halfW, bottomY - 3), new Point(cx - halfW * 0.45, bottomY), new Point(cx, bottomY), true, false);
            ctx.BezierTo(new Point(cx + halfW * 0.45, bottomY), new Point(cx + halfW, bottomY - 3), new Point(cx + halfW, topY + height * 0.72), true, false);
            ctx.BezierTo(new Point(cx + halfW, topY + height * 0.45), new Point(cx + halfW * 0.78, topY + 3), new Point(cx, topY), true, false);
        }
        g.Freeze();
        return g;
    }

    private void DrawKuroKeyBubble(DrawingContext dc, string text, double alpha, double age)
    {
        double ppd = VisualTreeHelper.GetDpi(this).PixelsPerDip;
        var formatted = new FormattedText(text, CultureInfo.CurrentUICulture, FlowDirection.LeftToRight,
            UiTypeface, 12.5, WhiteBrush, ppd);
        double w = Math.Max(26, formatted.Width + 16);
        double h = 19;
        double x = 70 - w / 2;
        double y = Math.Max(0.5, 2 - age * 4);
        double opacity = Math.Clamp(alpha * 1.6, 0, 1);
        dc.PushOpacity(opacity);
        dc.DrawRoundedRectangle(BubbleBrush, new Pen(BubbleBorderBrush, 1.0), new Rect(x, y, w, h), 9, 9);
        dc.DrawText(formatted, new Point(x + (w - formatted.Width) / 2, y + (h - formatted.Height) / 2));
        dc.Pop();
    }

    private void DrawText(DrawingContext dc, string text, double x, double y, double fontSize, Brush brush, double opacity)
    {
        double ppd = VisualTreeHelper.GetDpi(this).PixelsPerDip;
        var formatted = new FormattedText(text, CultureInfo.CurrentUICulture, FlowDirection.LeftToRight,
            UiTypeface, fontSize, brush, ppd);
        dc.PushOpacity(opacity);
        dc.DrawText(formatted, new Point(x, y));
        dc.Pop();
    }

    private static StreamGeometry ArcGeometry(Point start, Point control, Point end)
    {
        var geometry = new StreamGeometry();
        using (StreamGeometryContext ctx = geometry.Open())
        {
            ctx.BeginFigure(start, false, false);
            ctx.QuadraticBezierTo(control, end, true, false);
        }
        geometry.Freeze();
        return geometry;
    }

    private static Brush MakeBrush(string hex)
    {
        var brush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
        brush.Freeze();
        return brush;
    }

    private static Pen MakePen(string hex, double thickness)
    {
        var pen = new Pen(MakeBrush(hex), thickness)
        {
            StartLineCap = PenLineCap.Round,
            EndLineCap = PenLineCap.Round,
            LineJoin = PenLineJoin.Round,
        };
        pen.Freeze();
        return pen;
    }
}

/// <summary>桌宠时段状态。</summary>
public enum PetTimePeriod
{
    Day = 0,
    Morning = 1,
    Afternoon = 2,
    Night = 3,
}

/// <summary>桌宠空闲小动作。</summary>
public enum PetAction
{
    None = 0,
    Stretch = 1,
    Groom = 2,
    EarFlick = 3,
    TailChase = 4,
    Roll = 5,
    Sneeze = 6,
    Scratch = 7,
    LookAround = 8,
    Startle = 9,
}
