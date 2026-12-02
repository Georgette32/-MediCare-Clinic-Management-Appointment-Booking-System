// Browser-side text for the two languages. mcT("English text", value0, value1) returns the English text with {0}, {1}
// filled in, or the Arabic from the table below when the page is Arabic (<html lang="ar">). The key is the exact English
// text; a text with no entry stays English. Load this before site.js and the other page scripts. Keep one entry per line:
// a test (ClientTextTests) checks that every text the scripts pass to mcT has an entry here. Numbers stay Latin digits.
(function () {
    "use strict";

    var AR = {
        // Validation messages under a field.
        "Tick this box to continue.": "ضع علامة في هذا المربع للمتابعة.",
        "Choose an option.": "اختر أحد الخيارات.",
        "This field is required.": "هذا الحقل مطلوب.",
        "Enter a valid email address.": "أدخل بريدًا إلكترونيًا صحيحًا.",
        "Enter a valid web address.": "أدخل رابطًا صحيحًا.",
        "Enter a valid value.": "أدخل قيمة صحيحة.",
        "Use the format shown.": "استخدم الصيغة الموضحة.",
        "Use at least {0} characters.": "استخدم {0} حرفًا على الأقل.",
        "Use at most {0} characters.": "استخدم {0} حرفًا على الأكثر.",
        "Enter {0} or more.": "أدخل {0} أو أكثر.",
        "Enter {0} or less.": "أدخل {0} أو أقل.",
        "Enter a number.": "أدخل رقمًا.",

        // Mobile number checks.
        "Put + only at the start of the number, as in +201012345678.": "ضع علامة + في بداية الرقم فقط، مثل +201012345678.",
        "Only Egyptian numbers are accepted: start with +20 or 01.": "نقبل الأرقام المصرية فقط: ابدأ بـ +20 أو 01.",
        "Egyptian mobile numbers start with 01.": "أرقام الموبايل المصرية تبدأ بـ 01.",
        "Add the leading 0: Egyptian mobile numbers start with 01.": "أضف الصفر في البداية: أرقام الموبايل المصرية تبدأ بـ 01.",
        "This number is {0} digit short: a mobile number has 11 digits, like 01012345678.": "عدد الأرقام الناقصة: {0}. رقم الموبايل يتكون من 11 رقمًا، مثل 01012345678.",
        "This number is {0} digits short: a mobile number has 11 digits, like 01012345678.": "عدد الأرقام الناقصة: {0}. رقم الموبايل يتكون من 11 رقمًا، مثل 01012345678.",
        "This number has {0} digit too many: a mobile number has 11 digits, like 01012345678.": "عدد الأرقام الزائدة: {0}. رقم الموبايل يتكون من 11 رقمًا، مثل 01012345678.",
        "This number has {0} digits too many: a mobile number has 11 digits, like 01012345678.": "عدد الأرقام الزائدة: {0}. رقم الموبايل يتكون من 11 رقمًا، مثل 01012345678.",
        "Egyptian mobile numbers start with 010, 011, 012 or 015.": "أرقام الموبايل المصرية تبدأ بـ 010 أو 011 أو 012 أو 015.",

        // Patient search (reception).
        "Type at least 3 digits to search by phone number.": "اكتب 3 أرقام على الأقل للبحث برقم الهاتف.",
        "Search by a phone number or by a name, not both: remove the letters or the digits.": "ابحث برقم الهاتف أو بالاسم، وليس بالاثنين معًا: احذف الحروف أو الأرقام.",
        "Type at least 2 letters of the patient’s name.": "اكتب حرفين على الأقل من اسم المريض.",
        "Names can only contain letters, spaces, dots, apostrophes and dashes.": "يمكن أن يحتوي الاسم على حروف ومسافات ونقاط وفواصل علوية وشرطات فقط.",

        // Sign-in checks.
        "Enter your mobile number (patients) or your staff username.": "أدخل رقم الموبايل (للمرضى) أو اسم المستخدم (للموظفين).",
        "Usernames don’t contain spaces. Check for a space before or inside it.": "اسم المستخدم لا يحتوي على مسافات. تأكد من عدم وجود مسافة قبله أو بداخله.",
        "Add the part before @, as in name@clinic.com.": "أضف الجزء الذي قبل علامة @، مثل name@clinic.com.",
        "An email address has only one @.": "البريد الإلكتروني فيه علامة @ واحدة فقط.",
        "Add the part after @, as in name@clinic.com.": "أضف الجزء الذي بعد علامة @، مثل name@clinic.com.",
        "The part after @ looks incomplete, as in name@clinic.com.": "الجزء الذي بعد علامة @ يبدو ناقصًا، مثل name@clinic.com.",
        "This mixes letters into a phone number. Patients sign in with their mobile number only, like 01012345678.": "هذا الرقم فيه حروف. المرضى يسجلون الدخول برقم الموبايل فقط، مثل 01012345678.",
        "Enter your password.": "أدخل كلمة المرور.",
        "Your password can’t be only spaces.": "كلمة المرور لا يمكن أن تكون مسافات فقط.",
        "Passwords are at most 128 characters. Check that you pasted the right text.": "كلمة المرور لا تزيد عن 128 حرفًا. تأكد أنك لصقت النص الصحيح.",

        // Show / hide password.
        "Show password": "إظهار كلمة المرور",
        "Hide password": "إخفاء كلمة المرور",

        // Email verification page.
        "Code expires in": "ينتهي الرمز خلال",
        "Code expired": "انتهت صلاحية الرمز",
        "Resend in {0}": "إعادة الإرسال خلال {0}",
        "Resend code": "إعادة إرسال الرمز",
        "Send a new code": "إرسال رمز جديد",
        "This code has expired. Send a new one to continue.": "انتهت صلاحية هذا الرمز. أرسل رمزًا جديدًا للمتابعة.",
        "Send a new code to continue.": "أرسل رمزًا جديدًا للمتابعة.",
        "Enter all 6 digits.": "أدخل جميع الأرقام الستة.",
        "Too many attempts. Please wait a minute and try again.": "محاولات كثيرة. انتظر دقيقة ثم حاول مرة أخرى.",
        "No connection. Check your internet and try again.": "لا يوجد اتصال. تحقق من الإنترنت وحاول مرة أخرى.",
        "Something went wrong. Try again.": "حدث خطأ ما. حاول مرة أخرى.",
        "Email confirmed": "تم تأكيد بريدك الإلكتروني",
        "Welcome to MediCare, {0}. Your account is ready.": "أهلًا بك في MediCare يا {0}. حسابك جاهز.",
        "there": "عزيزي المريض",
        "Opening MediCare…": "جارٍ فتح MediCare…"
    };

    window.mcT = function (english) {
        var values = Array.prototype.slice.call(arguments, 1);
        var text = english;
        if (document.documentElement.lang === "ar" && Object.prototype.hasOwnProperty.call(AR, english)) text = AR[english];
        return text.replace(/\{(\d+)\}/g, function (placeholder, index) {
            return Number(index) < values.length ? String(values[index]) : placeholder;
        });
    };
})();
