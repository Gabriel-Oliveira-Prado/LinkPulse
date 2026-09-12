namespace LinkPulse.Server.Dtos;

public sealed class EmailRedefinicaoSenhaDTO
{
    public string Email { get; set; }
    public string Token { get; set; }
    public EmailRedefinicaoSenhaDTO(string email, string token)
    {
        Email = email;
        Token = token;
    }
}