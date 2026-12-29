using HelpDesk.Api.DTOs.Common;

namespace HelpDesk.Api.Interfaces;

public interface IUserContextResolver
{
    UserContext? Resolve();
}
