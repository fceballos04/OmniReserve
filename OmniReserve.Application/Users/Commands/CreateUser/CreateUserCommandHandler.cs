using MediatR;
using OmniReserve.Application.Common.Interfaces;
using OmniReserve.Domain.Entities;
using OmniReserve.Domain.ValueObjects;

namespace OmniReserve.Application.Users.Commands.CreateUser;

public class CreateUserCommandHandler : IRequestHandler<CreateUserCommand, Guid>
{

    public CreateUserCommandHandler(/* ... */ IPasswordHasher passwordHasher)
    {
        _passwordHasher = passwordHasher;
    }

    public async Task<Guid> Handle(CreateUserCommand request, CancellationToken cancellationToken)
    {
        var email = new EmailAddress(request.Email);
        

        string secureHash = _passwordHasher.Hash(request.Password);

        var user = new User(request.Name, email, secureHash);
        
        await _userRepository.AddAsync(user);

        return user.Id;
    }
}