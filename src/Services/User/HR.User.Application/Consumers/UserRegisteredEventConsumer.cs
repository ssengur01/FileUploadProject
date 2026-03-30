using HR.Shared.Contracts.Events;
using HR.Shared.Core.Interfaces;
using HR.User.Domain.Entities;
using MassTransit;
using Microsoft.Extensions.Logging;

namespace HR.User.Application.Consumers;

/// <summary>
/// Identity servisinden gelen UserRegisteredEvent mesajını dinler.
/// Mesaj alınınca yeni bir kullanıcı profili oluşturur.
/// Bu consumer sayesinde Identity ve User servisleri ASENKRON olarak ayrışmıştır.
/// </summary>
public class UserRegisteredEventConsumer : IConsumer<UserRegisteredEvent>
{
    private readonly IGenericRepository<UserProfile> _userRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILogger<UserRegisteredEventConsumer> _logger;

    public UserRegisteredEventConsumer(
        IGenericRepository<UserProfile> userRepository,
        IUnitOfWork unitOfWork,
        ILogger<UserRegisteredEventConsumer> logger)
    {
        _userRepository = userRepository;
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task Consume(ConsumeContext<UserRegisteredEvent> context)
    {
        var message = context.Message;

        _logger.LogInformation(
            "UserRegisteredEvent alındı. UserId: {UserId}, Email: {Email}",
            message.UserId, message.Email);

        
        var alreadyExists = await _userRepository.ExistsAsync(u => u.IdentityId == message.UserId);
        if (alreadyExists)
        {
            _logger.LogWarning("UserId {UserId} için profil zaten mevcut, işlem atlandı.", message.UserId);
            return;
        }

        var userProfile = new UserProfile
        {
            IdentityId = message.UserId,
            Email = message.Email,
            FirstName = message.FirstName,
            LastName = message.LastName,
            Role = UserRoles.Employee,
            IsActive = true
        };

        await _userRepository.AddAsync(userProfile);
        await _unitOfWork.SaveChangesAsync();

        _logger.LogInformation(
            "Kullanıcı profili oluşturuldu. ProfileId: {ProfileId}, IdentityId: {IdentityId}",
            userProfile.Id, userProfile.IdentityId);
    }
}
