using SportsClub.Application.Common.Messaging;
using SportsClub.Application.Common.Security;
using SportsClub.Application.Common.Validation;
using SportsClub.Domain.Common;

namespace SportsClub.Application.Users;

[RequiresPermission(Permissions.ManageUsers)]
public sealed record CreateUserCommand(string UserName, string DisplayName, string Role) : ICommand<NewUserAccount>;

internal sealed class CreateUserValidator : IValidator<CreateUserCommand>
{
    public IEnumerable<string> Validate(CreateUserCommand command)
    {
        if (command.UserName.Trim().Length is < 3 or > 64)
        {
            yield return "اسم المستخدم من 3 إلى 64 حرفًا.";
        }

        if (command.DisplayName.Trim().Length is < 1 or > 100)
        {
            yield return "الاسم مطلوب، وبحد أقصى 100 حرف.";
        }

        if (Roles.Find(command.Role) is null)
        {
            yield return "اختر الدور.";
        }
    }
}

internal sealed class CreateUserHandler(IUserAccounts accounts, ICurrentUser actor)
    : ICommandHandler<CreateUserCommand, NewUserAccount>
{
    public Task<Result<NewUserAccount>> Handle(CreateUserCommand command, CancellationToken cancellationToken) =>
        accounts.ExclusiveAsync<Result<NewUserAccount>>(
            async () => UserRules.CanCreate(actor, command.Role) is { } denied
                ? denied
                : await accounts.CreateAsync(command.UserName.Trim(), command.DisplayName.Trim(), command.Role),
            cancellationToken);
}
