using PayLink.Modules.PaymentProcessing.Domain.Enums;
using PayLink.Modules.PaymentProcessing.Domain.States;
using Xunit;

namespace PayLink.UnitTests.PaymentProcessing;

public sealed class PaymentStatePatternTests
{
    [Fact]
    public void State_matrix_permits_strictly_the_9_legal_section_2_5_transitions_and_forbids_all_55_others()
    {
        var legalEdges = new HashSet<(PaymentState From, PaymentState To)>
        {
            (PaymentState.Initiated, PaymentState.FundsHeld),
            (PaymentState.Initiated, PaymentState.Rejected),
            (PaymentState.FundsHeld, PaymentState.SentToBiller),
            (PaymentState.SentToBiller, PaymentState.Completed),
            (PaymentState.SentToBiller, PaymentState.Failed),
            (PaymentState.SentToBiller, PaymentState.Unknown),
            (PaymentState.Unknown, PaymentState.Completed),
            (PaymentState.Unknown, PaymentState.Failed),
            (PaymentState.Failed, PaymentState.Refunded)
        };

        var allStates = Enum.GetValues<PaymentState>();
        Assert.Equal(8, allStates.Length);

        var legalCount = 0;
        var illegalCount = 0;

        foreach (var from in allStates)
        {
            var stateObj = PaymentStateRegistry.From(from);
            Assert.Equal(from, stateObj.State);

            var expectedTerminal = from is PaymentState.Completed or PaymentState.Rejected or PaymentState.Refunded;
            Assert.Equal(expectedTerminal, stateObj.IsTerminal);

            foreach (var to in allStates)
            {
                var expected = legalEdges.Contains((from, to));
                Assert.Equal(expected, stateObj.CanTransitionTo(to));

                if (expected)
                {
                    legalCount++;
                }
                else
                {
                    illegalCount++;
                }
            }
        }

        Assert.Equal(9, legalCount);
        Assert.Equal(55, illegalCount);
    }
}
