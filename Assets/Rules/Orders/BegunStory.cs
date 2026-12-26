using System;
using Overdue.Asking;
using Overdue.Shops;
using Overdue.Stories;

namespace Overdue.Orders
{
    /// <summary>The story that the commands go to, with what is forgotten when another one begins.</summary>
    internal sealed class BegunStory
    {
        public BegunStory(Story story, IShops shops, IRequests requests, Action<string> log)
        {
            Story = story;
            Shop = new OpenShop(story, shops, requests);
            Mistakes = new Mistakes(log);
        }

        public Story Story { get; }

        public Party Party => Story.Party;

        public OpenShop Shop { get; }

        /// <summary>Each is told once in the story.</summary>
        public Mistakes Mistakes { get; }

        /// <summary>Whether a quest was given of which the player has not been told.</summary>
        public bool HasNews { get; set; }
    }
}
