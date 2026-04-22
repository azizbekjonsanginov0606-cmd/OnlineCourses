using Application.DTOs;

namespace Application.Interfaces.Services;


public interface IEmailService
{
    Task SendAsync(EmailMessageDto message);
}

