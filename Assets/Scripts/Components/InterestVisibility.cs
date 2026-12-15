using Fusion;

namespace FusionCasualMMO
{
    /// <summary>
    /// Manages the visibility of the GameObject based on its presence in the local player's area of interest.
    /// Implements <see cref="IInterestEnter"/> and <see cref="IInterestExit"/> to respond to interest events.
    /// </summary>
    public class InterestVisibility : NetworkBehaviour, IInterestEnter, IInterestExit, IStateAuthorityChanged
    {
        void IInterestEnter.InterestEnter(PlayerRef player)
        {
            gameObject.SetActive(true);
        }

        void IInterestExit.InterestExit(PlayerRef player)
        {
            gameObject.SetActive(false);
        }

        void IStateAuthorityChanged.StateAuthorityChanged()
        {
            // Fusion does not invoke interest callbacks for objects with local state authority (e.g. master client objects
            // after a master client switch), so the object could otherwise stay hidden by an earlier InterestExit.
            if (HasStateAuthority == true)
            {
                gameObject.SetActive(true);
            }
        }
    }
}
