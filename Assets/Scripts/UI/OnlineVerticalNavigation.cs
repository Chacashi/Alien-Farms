using UnityEngine.UI;

namespace AlienFarms.UI
{
    internal static class OnlineVerticalNavigation
    {
        public static bool IsUsable(Selectable item) =>
            item != null && item.isActiveAndEnabled && item.IsInteractable();

        public static void Append(ref Selectable last, Selectable item, bool horizontal = false)
        {
            if (!IsUsable(item))
            {
                return;
            }

            Navigation navigation = item.navigation;
            navigation.mode = Navigation.Mode.Explicit;
            navigation.selectOnUp = last;
            navigation.selectOnDown = null;
            navigation.selectOnLeft = horizontal ? last : null;
            navigation.selectOnRight = null;
            item.navigation = navigation;

            if (last != null)
            {
                navigation = last.navigation;
                navigation.selectOnDown = item;
                if (horizontal)
                {
                    navigation.selectOnRight = item;
                }

                last.navigation = navigation;
            }

            last = item;
        }
    }
}
