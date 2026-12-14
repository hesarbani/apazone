using Apazone.Application.Abstractions;
using MediatR;

namespace Apazone.Application.Features;

public sealed record ListPublishers : IRequest<IReadOnlyList<PublisherDto>>;
public sealed record CreatePublisher(string Name) : IRequest<PublisherDto>;

public sealed class ListPublishersHandler(ICurrentUser user, IPublisherRepository publishers) : IRequestHandler<ListPublishers, IReadOnlyList<PublisherDto>>
{
    public Task<IReadOnlyList<PublisherDto>> Handle(ListPublishers request, CancellationToken ct) => publishers.List(user.UserId, ct);
}
public sealed class CreatePublisherHandler(ICurrentUser user, IPublisherRepository publishers) : IRequestHandler<CreatePublisher, PublisherDto>
{
    public Task<PublisherDto> Handle(CreatePublisher request, CancellationToken ct) => publishers.Create(user.UserId, request.Name, ct);
}
