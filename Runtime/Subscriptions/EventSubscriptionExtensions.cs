using System;

namespace EgorLin.EventBus.Subscriptions
{
    public static class EventSubscriptionExtensions
    {
        public static void AddTo(this EventSubscription subscription, SubscriptionBag bag)
        {
            if (bag == null)
            {
                throw new ArgumentNullException(nameof(bag));
            }

            bag.Add(subscription);
        }
    }
}
