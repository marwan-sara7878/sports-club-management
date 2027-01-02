using Microsoft.AspNetCore.Identity;
using SportsClub.Domain.Common;

namespace SportsClub.Infrastructure.Identity;

/// <summary>Identity's English errors as Arabic messages.</summary>
internal static class IdentityErrors
{
    public static readonly Error WrongPassword = Error.Validation(
        "account.wrong_password", "كلمة المرور الحالية غير صحيحة، أو الحساب مقفل مؤقتًا.");

    public static Error From(IdentityResult result)
    {
        var codes = result.Errors.Select(error => error.Code).ToArray();

        if (codes.Contains(nameof(IdentityErrorDescriber.DuplicateUserName)))
        {
            return Error.Conflict("users.duplicate_user_name", "اسم المستخدم مستخدم من قبل.");
        }

        if (codes.Contains(nameof(IdentityErrorDescriber.InvalidUserName)))
        {
            return Error.Validation(
                "users.invalid_user_name", "اسم المستخدم يقبل الحروف الإنجليزية والأرقام والرموز - . _ @ + فقط.");
        }

        if (codes.Any(code => code.StartsWith("Password", StringComparison.Ordinal)))
        {
            return Error.Validation(
                "account.weak_password", "كلمة المرور قصيرة أو سهلة التخمين. استخدم كلمة أطول وأكثر تنوعًا.");
        }

        return Error.Failure("account.save_failed", "تعذر حفظ التغييرات. حاول مرة أخرى.");
    }
}
