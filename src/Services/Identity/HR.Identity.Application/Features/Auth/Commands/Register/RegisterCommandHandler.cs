using HR.Identity.Domain.Entities;
using HR.Shared.Contracts.Events;
using HR.Shared.Core.Interfaces;
using HR.Shared.Core.Wrappers;
using HR.Shared.Messaging.Abstractions;
using MediatR;

namespace HR.Identity.Application.Features.Auth.Commands.Register;

public class RegisterCommandHandler : IRequestHandler<RegisterCommand, Result<Guid>>
{
    private readonly IGenericRepository<ApplicationUser> _userRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IEventBus _eventBus;

    public RegisterCommandHandler(
        IGenericRepository<ApplicationUser> userRepository,
        IUnitOfWork unitOfWork,
        IEventBus eventBus)
    {
        _userRepository = userRepository;
        _unitOfWork = unitOfWork;
        _eventBus = eventBus;
    }

    public async Task<Result<Guid>> Handle(RegisterCommand request, CancellationToken cancellationToken)
    {
        // Check if user exists
        var exists = await _userRepository.ExistsAsync(u => u.Email == request.Email, cancellationToken);
        if (exists)
        {
            return Result<Guid>.Failure("Bu email adresi zaten kullanılıyor.");
        }

        // Create user
        var user = new ApplicationUser
        {
            Email = request.Email,
            FirstName = request.FirstName,
            LastName = request.LastName,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password)
        };

        await _userRepository.AddAsync(user, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        // Publish event to RabbitMQ
        var userRegisteredEvent = new UserRegisteredEvent(user.Id, user.Email, user.FirstName, user.LastName);
        await _eventBus.PublishAsync(userRegisteredEvent, cancellationToken);

        return Result<Guid>.Success(user.Id, "Kullanıcı başarıyla kaydedildi.");
    }
}
