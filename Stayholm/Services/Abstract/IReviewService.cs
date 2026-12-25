using Stayholm.Dtos.ReviewDtos;

namespace MYAcademy_StayholmProject.Services.Abstract
{
    public interface IReviewService
    {
        Task ModerateAsync(string id,string status,string? reply);
        Task ModerateVersionedAsync(string id,string status,string? reply,long version);
        Task<List<ResultReviewDto>> GetAllReviewsAsync();

        Task CreateReviewAsync(CreateReviewDto createReviewDto);

        Task UpdateReviewAsync(UpdateReviewDto updateReviewDto);

        Task DeleteReviewAsync(string id);

        Task<GetByIdReviewDto> GetByIdReviewAsync(string id);
    }
}
