using System;
using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace OneMoreClick.Converters
{
    /// <summary>
    /// Phase 2 (Win7 Safe-Mode UI) — bool → ToolTip สำหรับ toggle ที่ OS รองรับ/ไม่รองรับ:
    /// <para>value = true (ฟีเจอร์ใช้ได้) → คืน <see cref="DependencyProperty.UnsetValue"/>
    /// = ToolTip คง default (null) = ไม่มี tooltip ขึ้นเลย</para>
    /// <para>value = false (ฟีเจอร์ถูกปิด) → คืน ConverterParameter
    /// (ข้อความ tsundere ภาษาไทย ตามกฎ 7.1)</para>
    /// <para>หมายเหตุ: spec เดิมเขียนว่า "return empty string (no tooltip)" แต่ WPF
    /// ToolTip="" จะ render กล่อง tooltip ว่างๆ ตอน hover — ใช้ UnsetValue
    /// (= ค่า default ของ ToolTip property) จึงเป็น "ไม่มี tooltip" จริงตามเจตนา</para>
    /// </summary>
    public class InverseBoolToTsundereTooltipConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
            => (value is bool enabled && enabled) ? DependencyProperty.UnsetValue : (parameter as string);

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
            => throw new NotImplementedException();
    }
}