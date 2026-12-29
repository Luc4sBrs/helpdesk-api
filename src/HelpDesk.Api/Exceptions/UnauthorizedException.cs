namespace HelpDesk.Api.Exceptions;

public class UnauthorizedException(string message = "Usuário não autenticado.") : Exception(message);
