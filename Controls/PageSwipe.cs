namespace QCFood.Controls;

/// <summary>
/// A sideways swipe anywhere on the screen (D1: swipe the Today page to change day).
/// MAUI's SwipeGestureRecognizer on the page never fires because the CollectionView
/// takes the touch first (Rev164 test), so MainActivity watches every touch before
/// any view sees it and raises <see cref="Swiped"/>. Only the Today page listens,
/// and only while it is on screen. +1 = finger moved left (next day), -1 = right.
/// </summary>
public static class PageSwipe
{
    public static event Action<int>? Swiped;

    public static void Raise(int direction) => Swiped?.Invoke(direction);
}
