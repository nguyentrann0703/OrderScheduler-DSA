using System;
using System.Collections.Generic;
using OrderScheduler.Core.DataStructures;

namespace OrderScheduler.Tests;

public sealed class MinHeapTests
{
    private static int MaxIntComparison(int a, int b) => b.CompareTo(a);
    private static int MinIntComparison(int a, int b) => a.CompareTo(b);

    [Fact]
    public void Push10IntoMaxHeapExample_ProducesExpectedInternalArrayAndPopOrder()
    {
        var heap = new MinHeap<int>(MaxIntComparison);
        int[] initial = { 9, 7, 8, 3, 5, 6 };

        foreach (int value in initial)
        {
            heap.Push(value);
        }

        Assert.Equal(new[] { 9, 7, 8, 3, 5, 6 }, heap.ToArray());

        // Chèn thêm 10 vào [9,7,8,3,5,6] -> phải SiftUp lên gốc thành [10,7,9,3,5,6,8]
        heap.Push(10);

        Assert.Equal(7, heap.Count);
        Assert.Equal(10, heap.Peek());
        Assert.Equal(new[] { 10, 7, 9, 3, 5, 6, 8 }, heap.ToArray());

        // Pop phần tử gốc (10) -> 8 lên thay gốc rồi SiftDown về đúng [9,7,8,3,5,6]
        Assert.Equal(10, heap.Pop());
        Assert.Equal(new[] { 9, 7, 8, 3, 5, 6 }, heap.ToArray());

        var remaining = new List<int>();
        while (!heap.IsEmpty)
        {
            remaining.Add(heap.Pop());
        }

        Assert.Equal(new[] { 9, 8, 7, 6, 5, 3 }, remaining);
    }

    [Fact]
    public void EmptyHeap_PopAndPeek_ThrowInvalidOperationException()
    {
        var heap = new MinHeap<int>(MinIntComparison);

        Assert.True(heap.IsEmpty);
        Assert.Equal(0, heap.Count);
        Assert.Throws<InvalidOperationException>(() => heap.Peek());
        Assert.Throws<InvalidOperationException>(() => heap.Pop());

        heap.Push(42);
        Assert.False(heap.IsEmpty);
        Assert.Equal(42, heap.Pop());

        Assert.True(heap.IsEmpty);
        Assert.Throws<InvalidOperationException>(() => heap.Peek());
        Assert.Throws<InvalidOperationException>(() => heap.Pop());
    }

    [Fact]
    public void Constructor_NullComparison_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => new MinHeap<int>(null!));
    }

    [Fact]
    public void DrainAllItems_EmptiesHeapAndAllowsReuse()
    {
        var heap = new MinHeap<int>(MinIntComparison);
        heap.Push(10);
        heap.Push(2);
        heap.Push(5);

        Assert.Equal(2, heap.Pop());
        Assert.Equal(5, heap.Pop());
        Assert.Equal(10, heap.Pop());

        Assert.True(heap.IsEmpty);
        Assert.Equal(0, heap.Count);

        heap.Push(7);
        heap.Push(3);
        Assert.Equal(3, heap.Pop());
        Assert.Equal(7, heap.Pop());
    }

    [Fact]
    public void Random2000Operations_MatchesDotNetPriorityQueue()
    {
        var customHeap = new MinHeap<int>(MinIntComparison);
        var referenceQueue = new PriorityQueue<int, int>();
        var rng = new Random(20261215);

        for (int step = 0; step < 2000; step++)
        {
            bool shouldPush = customHeap.IsEmpty || rng.NextDouble() < 0.6;
            if (shouldPush)
            {
                int value = rng.Next(-500, 501);
                customHeap.Push(value);
                referenceQueue.Enqueue(value, value);
            }
            else
            {
                Assert.Equal(referenceQueue.Peek(), customHeap.Peek());
                int poppedCustom = customHeap.Pop();
                int poppedRef = referenceQueue.Dequeue();
                Assert.Equal(poppedRef, poppedCustom);
            }

            Assert.Equal(referenceQueue.Count, customHeap.Count);
        }

        while (!customHeap.IsEmpty)
        {
            Assert.Equal(referenceQueue.Dequeue(), customHeap.Pop());
        }

        Assert.Equal(0, referenceQueue.Count);
    }
}
