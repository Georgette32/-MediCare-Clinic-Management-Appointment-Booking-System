using System.Globalization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using MediCare.Web;

namespace MediCare.Tests.Integration;

/// <summary>Server-made messages (validation, alerts) follow the language at the moment they are shown.</summary>
[Collection(PageWorldCollection.Name)]
public sealed class LocalizedMessagesTests(PageWorldFixture world)
{
    private const string EnterPassword = "Enter your password.";
    private const string EnterPasswordArabic = "أدخل كلمة المرور.";
    private const string NoUnread = "No unread notifications.";
    private const string NoUnreadArabic = "لا توجد إشعارات غير مقروءة.";
    private const string MarkedRead = "Notifications marked as read.";
    private const string MarkedReadArabic = "تم تحديد الإشعارات كمقروءة.";
    private const string BadNameArabic = "اكتب اسمًا لا يزيد عن 200 حرف.";

    private static Task<HttpResponseMessage> SetArabicAsync(PageSession session, string returnUrl) =>
        session.PostFormAsync("/Language/Set", "/Account/Login", [new("language", "ar"), new("returnUrl", returnUrl)]);

    private static Task<HttpResponseMessage> PostLoginAsync(PageSession session, string userName, string password) =>
        session.PostFormAsync("/Account/Login", "/Account/Login", [new("UserName", userName), new("Password", password)]);

    [Fact]
    public async Task Login_validation_messages_are_arabic()
    {
        var session = PageSession.Anonymous(world.Factory);
        await SetArabicAsync(session, "/Account/Login");

        var response = await PostLoginAsync(session, string.Empty, string.Empty);
        var html = await response.Content.ReadAsStringAsync();

        Assert.Contains(EnterPasswordArabic, html, StringComparison.Ordinal);
        Assert.DoesNotContain(EnterPassword, html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Login_validation_messages_stay_english_by_default()
    {
        var session = PageSession.Anonymous(world.Factory);

        var response = await PostLoginAsync(session, string.Empty, string.Empty);
        var html = await response.Content.ReadAsStringAsync();

        Assert.Contains(EnterPassword, html, StringComparison.Ordinal);
        Assert.DoesNotContain(EnterPasswordArabic, html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_message_added_from_code_is_arabic_on_the_sign_in_page()
    {
        var session = PageSession.Anonymous(world.Factory);
        await SetArabicAsync(session, "/Account/Login");

        // A username with a space passes [Required] and is refused by InputChecks, in code.
        var html = await (await PostLoginAsync(session, "doctor name", "Some-password-1!")).Content.ReadAsStringAsync();

        Assert.Contains("اسم المستخدم لا يحتوي على مسافات.", html, StringComparison.Ordinal);
        Assert.DoesNotContain("contain spaces", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_wrong_password_message_is_arabic()
    {
        var session = PageSession.Anonymous(world.Factory);
        await SetArabicAsync(session, "/Account/Login");

        var html = await (await PostLoginAsync(session, "01012345678", "Not-the-password-1!")).Content.ReadAsStringAsync();

        Assert.Contains("رقم الموبايل أو كلمة المرور غير صحيحة", html, StringComparison.Ordinal);
        Assert.DoesNotContain("is incorrect", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_status_message_is_arabic_after_switching_and_english_by_default()
    {
        var englishUser = await world.Data.CreateDoctorAsync();
        var english = await PageSession.SignInAsync(world.Factory, englishUser.UserName, englishUser.Password);
        await english.PostFormAsync("/Notifications/MarkAllRead", "/Notifications", []);
        var englishHtml = await english.GetOkHtmlAsync("/Notifications");
        Assert.Contains(NoUnread, englishHtml, StringComparison.Ordinal);
        Assert.DoesNotContain(NoUnreadArabic, englishHtml, StringComparison.Ordinal);

        var arabicUser = await world.Data.CreateDoctorAsync();
        var arabic = await PageSession.SignInAsync(world.Factory, arabicUser.UserName, arabicUser.Password);
        await SetArabicAsync(arabic, "/Notifications");
        await arabic.PostFormAsync("/Notifications/MarkAllRead", "/Notifications", []);
        var arabicHtml = await arabic.GetOkHtmlAsync("/Notifications");
        Assert.Contains(NoUnreadArabic, arabicHtml, StringComparison.Ordinal);
        Assert.DoesNotContain(NoUnread, arabicHtml, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Marking_unread_notifications_read_shows_the_fixed_sentence_in_both_languages()
    {
        var doctor = await world.Data.CreateDoctorAsync();
        var session = await PageSession.SignInAsync(world.Factory, doctor.UserName, doctor.Password);
        await world.Data.AddNotificationAsync(doctor.UserId, "First", DateTimeOffset.UtcNow.AddMinutes(-3));
        await world.Data.AddNotificationAsync(doctor.UserId, "Second", DateTimeOffset.UtcNow.AddMinutes(-2));
        await session.PostFormAsync("/Notifications/MarkAllRead", "/Notifications", []);
        Assert.Contains(MarkedRead, await session.GetOkHtmlAsync("/Notifications"), StringComparison.Ordinal);

        await world.Data.AddNotificationAsync(doctor.UserId, "Third", DateTimeOffset.UtcNow.AddMinutes(-1));
        await SetArabicAsync(session, "/Notifications");
        await session.PostFormAsync("/Notifications/MarkAllRead", "/Notifications", []);
        var html = await session.GetOkHtmlAsync("/Notifications");

        Assert.Contains(MarkedReadArabic, html, StringComparison.Ordinal);
        Assert.DoesNotContain(MarkedRead, html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task An_error_message_from_the_profile_page_is_arabic()
    {
        var doctor = await world.Data.CreateDoctorAsync();
        var session = await PageSession.SignInAsync(world.Factory, doctor.UserName, doctor.Password);
        await SetArabicAsync(session, "/Account/Profile");

        await session.PostFormAsync("/Account/ProfileName", "/Account/Profile", [new("FullName", string.Empty)]);
        var html = await session.GetOkHtmlAsync("/Account/Profile");

        Assert.Contains(BadNameArabic, html, StringComparison.Ordinal);
        Assert.DoesNotContain("Enter a name of up to 200 characters.", html, StringComparison.Ordinal);
    }

    [Fact]
    public void An_untranslated_message_falls_back_to_english()
    {
        var localizer = world.Factory.Services.GetRequiredService<IStringLocalizer<SharedResource>>();
        var previous = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("ar");

            Assert.Equal("zzz untranslated", localizer["zzz untranslated"].Value);
            Assert.True(localizer["zzz untranslated"].ResourceNotFound);
            Assert.Equal(EnterPasswordArabic, localizer[EnterPassword].Value);
        }
        finally
        {
            CultureInfo.CurrentUICulture = previous;
        }
    }

    [Fact]
    public async Task A_value_inside_a_localized_message_is_html_encoded()
    {
        var doctor = await world.Data.CreateDoctorAsync("<script>alert(1)</script> Dr");
        var session = await PageSession.SignInAsync(world.Factory, doctor.UserName, doctor.Password);
        await SetArabicAsync(session, "/Doctor/Queue");

        var html = await session.GetOkHtmlAsync("/Doctor/Queue");

        Assert.Contains("lang=\"ar\"", html, StringComparison.Ordinal);
        Assert.Contains("&lt;script&gt;alert(1)&lt;/script&gt;", html, StringComparison.Ordinal);
        Assert.DoesNotContain("<script>alert", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task The_forgot_password_confirmation_is_arabic()
    {
        var session = PageSession.Anonymous(world.Factory);
        await SetArabicAsync(session, "/Account/ForgotPassword");

        await session.PostFormAsync("/Account/ForgotPassword", "/Account/ForgotPassword", [new("UserName", $"nobody-{Guid.NewGuid():N}@example.invalid")]);
        var html = await session.GetOkHtmlAsync("/Account/ForgotPassword");

        Assert.Contains("فقد أرسلنا إليه رابطًا لاختيار كلمة مرور جديدة", html, StringComparison.Ordinal);
        Assert.DoesNotContain("we have sent it a link", html, StringComparison.Ordinal);
    }

    private static Task<HttpResponseMessage> PostRegisterAsync(PageSession session, string phone, string name, string email, string password, string confirm) =>
        session.PostFormAsync("/Account/Register", "/Account/Register",
            [new("PhoneNumber", phone), new("FullName", name), new("Email", email), new("Password", password), new("ConfirmPassword", confirm)]);

    [Fact]
    public async Task Default_validation_messages_are_arabic_on_the_registration_form()
    {
        var session = PageSession.Anonymous(world.Factory);
        await SetArabicAsync(session, "/Account/Register");

        var html = await (await PostRegisterAsync(session, string.Empty, string.Empty, "a@b.com", string.Empty, string.Empty)).Content.ReadAsStringAsync();

        Assert.Contains("حقل الاسم الكامل مطلوب.", html, StringComparison.Ordinal);
        Assert.Contains("حقل رقم الموبايل المصري مطلوب.", html, StringComparison.Ordinal);
        Assert.Contains("حقل كلمة المرور مطلوب.", html, StringComparison.Ordinal);
        Assert.DoesNotContain("field is required", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Length_and_match_messages_are_arabic_on_the_registration_form()
    {
        var session = PageSession.Anonymous(world.Factory);
        await SetArabicAsync(session, "/Account/Register");

        var html = await (await PostRegisterAsync(session, "01012345678", new string('n', 201), "a@b.com", "short", "different")).Content.ReadAsStringAsync();

        Assert.Contains("حقل الاسم الكامل يجب ألا يزيد عن 200 حرفًا.", html, StringComparison.Ordinal);
        Assert.Contains("حقل كلمة المرور يجب ألا يقل عن 12 حرفًا.", html, StringComparison.Ordinal);
        Assert.Contains("غير متطابقين", html, StringComparison.Ordinal);
        Assert.DoesNotContain("maximum length", html, StringComparison.Ordinal);
        Assert.DoesNotContain("minimum length", html, StringComparison.Ordinal);
        Assert.DoesNotContain("do not match", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task The_registration_form_validation_text_is_english_by_default()
    {
        var html = await (await PostRegisterAsync(PageSession.Anonymous(world.Factory), string.Empty, new string('n', 201), "a@b.com", "short", "different")).Content.ReadAsStringAsync();

        Assert.Contains("The Egyptian mobile number field is required.", html, StringComparison.Ordinal);
        Assert.Contains("The field Full name must be a string with a maximum length of 200.", html, StringComparison.Ordinal);
        Assert.Contains("The field Password must be a string or array type with a minimum length of &#x27;12&#x27;.", html, StringComparison.Ordinal);
        Assert.Contains("&#x27;Confirm password&#x27; and &#x27;Password&#x27; do not match.", html, StringComparison.Ordinal);
    }

    [Fact]
    public void Messages_with_a_number_inside_are_whole_sentences_in_both_languages()
    {
        var localizer = world.Factory.Services.GetRequiredService<IStringLocalizer<SharedResource>>();
        var previous = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("en");
            Assert.Equal("This number is 4 digits short: a mobile number has 11 digits, like 01012345678.", MediCare.Web.Models.InputChecks.FullMobileProblem("0101234", localizer));
            Assert.Equal("This number is 1 digit short: a mobile number has 11 digits, like 01012345678.", MediCare.Web.Models.InputChecks.FullMobileProblem("0101234567", localizer));
            Assert.Equal("This number has 1 digit too many: a mobile number has 11 digits, like 01012345678.", MediCare.Web.Models.InputChecks.FullMobileProblem("010123456789", localizer));
            Assert.Equal(MediCare.Web.Models.InputChecks.FullMobileProblem("0101234"), MediCare.Web.Models.InputChecks.FullMobileProblem("0101234", localizer));

            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("ar");
            Assert.Equal("عدد الأرقام الناقصة: 4. رقم الموبايل يتكون من 11 رقمًا، مثل 01012345678.", MediCare.Web.Models.InputChecks.FullMobileProblem("0101234", localizer));
            Assert.Equal("عدد الأرقام الزائدة: 1. رقم الموبايل يتكون من 11 رقمًا، مثل 01012345678.", MediCare.Web.Models.InputChecks.FullMobileProblem("010123456789", localizer));
            Assert.Equal("انتظر 30 ثانية قبل طلب رمز آخر.", localizer["Wait {0} seconds before asking for another code.", 30].Value);
            Assert.Equal("الرمز غير مطابق. المحاولات المتبقية: 1.", localizer["That code doesn't match. {0} try left.", 1].Value);
        }
        finally
        {
            CultureInfo.CurrentUICulture = previous;
        }
    }

    [Fact]
    public async Task A_phone_length_message_is_arabic_on_the_sign_in_page()
    {
        var session = PageSession.Anonymous(world.Factory);
        await SetArabicAsync(session, "/Account/Login");

        var html = await (await PostLoginAsync(session, "0101234", "Some-password-1!")).Content.ReadAsStringAsync();

        Assert.Contains("عدد الأرقام الناقصة: 4.", html, StringComparison.Ordinal);
        Assert.DoesNotContain("digits short", html, StringComparison.Ordinal);
    }
}
