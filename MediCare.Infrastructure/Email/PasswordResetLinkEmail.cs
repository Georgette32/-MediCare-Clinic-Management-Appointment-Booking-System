using System.Net;

namespace MediCare.Infrastructure.Email;

/// <summary>
/// The branded "choose a new password" message sent when someone uses "Forgot password". The link is one-time and lasts one hour;
/// the current password keeps working until the link is used.
/// </summary>
public static class PasswordResetLinkEmail
{
    private const string Font = "'Readex Pro','Segoe UI',Helvetica,Arial,sans-serif";

    public static EmailMessage Build(string fullName, string resetUrl, string toAddress)
    {
        var firstName = VerificationEmail.FirstName(fullName);

        if (VerificationEmail.IsArabic)
            return BuildArabic(fullName, resetUrl, toAddress);

        var text =
            $"Hi {firstName}, someone asked to reset the password of your MediCare account.\n\n" +
            "Choose a new password at this link:\n\n" +
            $"{resetUrl}\n\n" +
            "The link works once, for one hour. Your current password keeps working until you use it.\n\n" +
            "Didn't ask for this? Ignore this email; nothing has changed.\n\nMediCare\n";

        var html = $$"""
<!doctype html>
<html lang="en">
<head><meta charset="utf-8"><meta name="viewport" content="width=device-width, initial-scale=1"><meta name="color-scheme" content="light only"><title>Choose a new password</title></head>
<body style="margin:0;padding:0;background:#eef3fa;">
<table role="presentation" width="100%" cellpadding="0" cellspacing="0" border="0" style="background:#eef3fa;"><tr><td align="center" style="padding:40px 16px;">
  <table role="presentation" width="560" cellpadding="0" cellspacing="0" border="0" style="width:100%;max-width:560px;background:#ffffff;border:1px solid #d2dded;border-radius:16px;overflow:hidden;font-family:{{Font}};color:#0b1f3f;">
    <tr><td style="background:#0a1f44;padding:26px 40px;">
      <img src="cid:{{VerificationEmail.MarkContentId}}" width="36" height="36" alt="MediCare" style="display:inline-block;vertical-align:middle;border:0;">
      <span style="display:inline-block;vertical-align:middle;margin-left:10px;font-size:22px;line-height:28px;font-weight:600;color:#ffffff;">Medi<span style="color:#2ec4c6;">Care</span></span>
    </td></tr>
    <tr><td style="height:4px;line-height:4px;font-size:0;background:#1456a8;background-image:linear-gradient(90deg,#1456a8,#2ec4c6);">&nbsp;</td></tr>
    <tr><td style="padding:40px 40px 0;">
      <h1 style="margin:0 0 14px;font-size:26px;line-height:34px;font-weight:600;">Choose a new password</h1>
      <p style="margin:0;font-size:15px;line-height:24px;color:#4b5f80;">Hi {{Encode(firstName)}}, someone asked to reset the password of your MediCare account.</p>
    </td></tr>
    <tr><td style="padding:22px 40px 0;"><a href="{{Encode(resetUrl)}}" style="display:inline-block;background:#1456a8;color:#ffffff;text-decoration:none;font-weight:600;font-size:15px;padding:12px 22px;border-radius:10px;">Choose a new password</a></td></tr>
    <tr><td style="padding:24px 40px 0;font-size:15px;line-height:24px;color:#4b5f80;">The link works once, for one hour. Your current password keeps working until you use it.</td></tr>
    <tr><td style="padding:24px 40px 36px;font-size:13px;line-height:20px;color:#4b5f80;">{{Encode("Didn't ask for this? Ignore this email; nothing has changed.")}}</td></tr>
  </table>
  <p style="margin:20px 0 0;font-family:{{Font}};font-size:12px;line-height:18px;color:#6a7fa0;">MediCare &middot; This is an automated message; replies aren&rsquo;t read.</p>
</td></tr></table>
</body>
</html>
""";

        return new EmailMessage(toAddress, fullName, "Choose a new MediCare password", html, text,
            [new EmailInlineImage(VerificationEmail.MarkContentId, "image/png", VerificationEmail.Asset("mark.png"))],
            Sensitive: true);
    }

    // Arabic version: same facts. The link is Latin, so it sits on its own line in the text and in a left-to-right element in the HTML.
    private static EmailMessage BuildArabic(string fullName, string resetUrl, string toAddress)
    {
        var firstName = VerificationEmail.FirstName(fullName, "عزيزي المستخدم");

        var text =
            $"مرحبًا {firstName}، طلب أحدهم إعادة تعيين كلمة مرور حسابك في MediCare.\n\n" +
            "اختر كلمة مرور جديدة من هذا الرابط:\n\n" +
            $"{resetUrl}\n\n" +
            "يعمل الرابط مرة واحدة ولمدة ساعة. تظل كلمة مرورك الحالية تعمل حتى تستخدمه.\n\n" +
            "لم تطلب هذا؟ تجاهل هذه الرسالة؛ لم يتغير شيء.\n\nMediCare\n";

        var html = $$"""
<!doctype html>
<html lang="ar" dir="rtl">
<head><meta charset="utf-8"><meta name="viewport" content="width=device-width, initial-scale=1"><meta name="color-scheme" content="light only"><title>اختر كلمة مرور جديدة</title></head>
<body dir="rtl" style="margin:0;padding:0;background:#eef3fa;">
<table role="presentation" width="100%" cellpadding="0" cellspacing="0" border="0" dir="rtl" style="background:#eef3fa;"><tr><td align="center" style="padding:40px 16px;">
  <table role="presentation" width="560" cellpadding="0" cellspacing="0" border="0" dir="rtl" style="width:100%;max-width:560px;background:#ffffff;border:1px solid #d2dded;border-radius:16px;overflow:hidden;font-family:{{Font}};color:#0b1f3f;text-align:right;">
    <tr><td style="background:#0a1f44;padding:26px 40px;text-align:right;">
      <img src="cid:{{VerificationEmail.MarkContentId}}" width="36" height="36" alt="MediCare" style="display:inline-block;vertical-align:middle;border:0;">
      <span dir="ltr" style="display:inline-block;vertical-align:middle;margin-right:10px;font-size:22px;line-height:28px;font-weight:600;color:#ffffff;">Medi<span style="color:#2ec4c6;">Care</span></span>
    </td></tr>
    <tr><td style="height:4px;line-height:4px;font-size:0;background:#1456a8;background-image:linear-gradient(90deg,#1456a8,#2ec4c6);">&nbsp;</td></tr>
    <tr><td style="padding:40px 40px 0;text-align:right;">
      <h1 style="margin:0 0 14px;font-size:26px;line-height:38px;font-weight:600;">اختر كلمة مرور جديدة</h1>
      <p style="margin:0;font-size:15px;line-height:26px;color:#4b5f80;">مرحبًا {{Encode(firstName)}}، طلب أحدهم إعادة تعيين كلمة مرور حسابك في MediCare.</p>
    </td></tr>
    <tr><td style="padding:22px 40px 0;text-align:right;"><a href="{{Encode(resetUrl)}}" style="display:inline-block;background:#1456a8;color:#ffffff;text-decoration:none;font-weight:600;font-size:15px;padding:12px 22px;border-radius:10px;">اختر كلمة مرور جديدة</a></td></tr>
    <tr><td style="padding:16px 40px 0;font-size:13px;line-height:22px;color:#4b5f80;text-align:right;"><span dir="ltr" style="direction:ltr;unicode-bidi:embed;word-break:break-all;">{{Encode(resetUrl)}}</span></td></tr>
    <tr><td style="padding:24px 40px 0;font-size:15px;line-height:26px;color:#4b5f80;text-align:right;">يعمل الرابط مرة واحدة ولمدة ساعة. تظل كلمة مرورك الحالية تعمل حتى تستخدمه.</td></tr>
    <tr><td style="padding:24px 40px 36px;font-size:13px;line-height:22px;color:#4b5f80;text-align:right;">{{Encode("لم تطلب هذا؟ تجاهل هذه الرسالة؛ لم يتغير شيء.")}}</td></tr>
  </table>
  <p dir="rtl" style="margin:20px 0 0;font-family:{{Font}};font-size:12px;line-height:20px;color:#6a7fa0;text-align:right;">MediCare &middot; هذه رسالة آلية؛ لا تتم قراءة الردود.</p>
</td></tr></table>
</body>
</html>
""";

        return new EmailMessage(toAddress, fullName, "اختر كلمة مرور جديدة لـ MediCare", html, text,
            [new EmailInlineImage(VerificationEmail.MarkContentId, "image/png", VerificationEmail.Asset("mark.png"))],
            Sensitive: true);
    }

    private static string Encode(string value) => WebUtility.HtmlEncode(value);
}
