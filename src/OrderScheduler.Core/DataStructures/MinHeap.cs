namespace OrderScheduler.Core.DataStructures;

public sealed class MinHeap<T>
{
    private readonly List<T> _items = new();
    private readonly Comparison<T> _comparison;

    public int Count
    {
        get { return _items.Count; }
    }

    public bool IsEmpty
    {
        get { return _items.Count == 0; }
    }

    public MinHeap(Comparison<T> comparison)
    {
        _comparison = comparison ?? throw new ArgumentNullException(nameof(comparison));
    }

    public void Push(T item)
    {
        _items.Add(item);
        SiftUp(_items.Count - 1);
    }

    public T Peek()
    {
        if (IsEmpty)
            throw new InvalidOperationException("MinHeap đang rỗng.");
        return _items[0];
    }

    public T Pop()
    {
        if (IsEmpty)
            throw new InvalidOperationException("MinHeap đang rỗng.");

        T root = _items[0];
        int last = _items.Count - 1;
        _items[0] = _items[last];
        _items.RemoveAt(last);

        if (_items.Count > 0)
            SiftDown(0);

        return root;
    }

    public T[] ToArray()
    {
        return _items.ToArray();
    }

    private void SiftUp(int i)
    {
        // Đẩy phần tử lên trên nếu nhỏ hơn nút cha: parent = (i - 1) / 2
        while (i > 0)
        {
            int parent = (i - 1) / 2;
            if (_comparison(_items[i], _items[parent]) >= 0)
                break;

            Swap(i, parent);
            i = parent;
        }
    }

    private void SiftDown(int i)
    {
        // Vun xuống nút con nhỏ hơn: con trái = 2*i + 1, con phải = 2*i + 2
        int n = _items.Count;
        while (true)
        {
            int left = 2 * i + 1;
            int right = 2 * i + 2;
            int smallest = i;

            if (left < n && _comparison(_items[left], _items[smallest]) < 0)
                smallest = left;
            if (right < n && _comparison(_items[right], _items[smallest]) < 0)
                smallest = right;

            if (smallest == i)
                break;

            Swap(i, smallest);
            i = smallest;
        }
    }

    private void Swap(int i, int j)
    {
        (_items[i], _items[j]) = (_items[j], _items[i]);
    }
}
