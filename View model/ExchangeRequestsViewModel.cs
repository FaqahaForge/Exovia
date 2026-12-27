
using Exovia.Models;

namespace Exovia.ViewModels
{
    public class ExchangeRequestsViewModel
    {
        public List<LearningRequest> SentRequests { get; set; } = new();

        public List<LearningRequest> ReceivedRequests { get; set; } = new();

        public HashSet<int> FeedbackSubmittedRequestIds { get; set; } = new();
    }
}
