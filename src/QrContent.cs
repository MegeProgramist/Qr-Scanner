using System;

namespace QrScan
{
    internal static class QrContent
    {
        /// <summary>Определяет понятный тип содержимого и можно ли его открыть.</summary>
        public static string Describe(string text, out bool canOpen)
        {
            canOpen = false;
            if (string.IsNullOrEmpty(text))
                return "Пустой QR-код";

            string trimmed = text.Trim();
            string lower = trimmed.ToLowerInvariant();

            if (lower.StartsWith("http://") || lower.StartsWith("https://"))
            {
                canOpen = true;
                return "Ссылка";
            }
            if (lower.StartsWith("mailto:"))
            {
                canOpen = true;
                return "Адрес электронной почты";
            }
            if (lower.StartsWith("tel:"))
            {
                canOpen = true;
                return "Телефон";
            }
            if (lower.StartsWith("geo:"))
            {
                canOpen = true;
                return "Координаты";
            }
            if (lower.StartsWith("wifi:"))
                return "Wi-Fi сеть";
            if (lower.StartsWith("begin:vcard"))
                return "Контакт (vCard)";
            if (lower.StartsWith("begin:vevent"))
                return "Событие календаря";
            if (lower.StartsWith("smsto:") || lower.StartsWith("sms:"))
                return "SMS";
            if (lower.StartsWith("bitcoin:"))
                return "Bitcoin-адрес";
            if (lower.StartsWith("otpauth:"))
                return "Двухфакторный код (OTP)";

            return "Текст";
        }
    }
}
