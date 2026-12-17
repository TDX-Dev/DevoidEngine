
using DevoidEngine.Util;
using System.Numerics;

namespace DevoidEngine.UI
{
    public class UIFlexboxNode : UINode
    {
        private struct FlexLine
        {
            public int StartIndex;
            public int Count;
            public float MainSize;
            public float CrossSize;
        }

        private readonly List<FlexLine> measuredLines = [];
        private readonly List<Vector2> measuredSizes = [];
        private readonly List<float> measuredMainSizes = [];

        public FlexDirection Direction = FlexDirection.Row;
        public JustifyContent Justify = JustifyContent.Start;
        public AlignItems Align = AlignItems.Stretch;
        public FlexWrap Wrap = FlexWrap.NoWrap;
        public Padding Padding = new();
        public float Gap = 0f;

        // MEASURE

        public override Vector2 MeasureCore(Vector2 availableSize)
        {
            Vector2 innerAvailableSize = new(
                Math.Max(0f, availableSize.X - Padding.Horizontal),
                Math.Max(0f, availableSize.Y - Padding.Vertical)
            );

            List<UINode> children = GetLayoutChildren();
            int count = children.Count;

            measuredLines.Clear();
            measuredSizes.Clear();
            measuredMainSizes.Clear();

            if (count == 0)
                return Vector2.Max(
                    PreferredSize,
                    new Vector2(Padding.Horizontal, Padding.Vertical)
                );

            measuredSizes.Capacity = Math.Max(measuredSizes.Capacity, count);
            measuredMainSizes.Capacity = Math.Max(measuredMainSizes.Capacity, count);

            float availableMain = FlexboxTools.Main(innerAvailableSize, Direction);
            bool constrainedMain = availableMain > 0f;

            // First pass: intrinsic measurement.

            for (int i = 0; i < count; i++)
            {
                UINode child = children[i];
                Vector2 size = child.Measure(innerAvailableSize);

                measuredSizes.Add(size);

                float basis = child.Layout.FlexBasis > 0f
                    ? child.Layout.FlexBasis
                    : FlexboxTools.Main(size, Direction);

                float mainSize = Math.Clamp(
                    basis,
                    FlexboxTools.Main(child.MinSize, Direction),
                    GetMaxMain(child)
                );

                measuredMainSizes.Add(mainSize);
            }

            if (Wrap == FlexWrap.NoWrap)
            {
                ResolveSingleLineMeasurement(children, innerAvailableSize);
            }
            else
            {
                ResolveWrappedMeasurement(children, innerAvailableSize, constrainedMain);
            }

            float contentMain = 0f;
            float contentCross = 0f;

            if (Wrap == FlexWrap.NoWrap)
            {
                for (int i = 0; i < count; i++)
                {
                    contentMain += measuredMainSizes[i];

                    contentCross = Math.Max(
                        contentCross,
                        FlexboxTools.Cross(measuredSizes[i], Direction)
                    );
                }

                contentMain += Gap * Math.Max(0, count - 1);
            }
            else
            {
                foreach (FlexLine line in measuredLines)
                {
                    contentMain = Math.Max(contentMain, line.MainSize);

                    if (contentCross > 0f)
                        contentCross += Gap;

                    contentCross += line.CrossSize;
                }
            }

            Vector2 contentSize = FlexboxTools.FromMainCross(
                contentMain,
                contentCross,
                Direction
            );

            Vector2 desiredSize = new(
                contentSize.X + Padding.Horizontal,
                contentSize.Y + Padding.Vertical
            );

            return Vector2.Max(PreferredSize, desiredSize);
        }

        private void ResolveSingleLineMeasurement(
            List<UINode> children,
            Vector2 availableSize)
        {
            int count = children.Count;

            float containerMain = FlexboxTools.Main(availableSize, Direction);
            float totalGap = Gap * Math.Max(0, count - 1);
            float remainingSpace = containerMain - totalGap;

            Span<bool> frozen = count <= 64
                ? stackalloc bool[count]
                : new bool[count];

            // FLEX BASES

            for (int i = 0; i < count; i++)
            {
                UINode child = children[i];

                float basis = measuredMainSizes[i];

                remainingSpace -= basis;

                frozen[i] =
                    FlexboxTools.IsFitContent(Direction, child, true) ||
                    child.Layout.FlexGrowMain <= 0f;
            }

            // FLEX GROW

            while (remainingSpace > 0.0001f)
            {
                float totalGrow = 0f;

                for (int i = 0; i < count; i++)
                {
                    if (!frozen[i])
                        totalGrow += children[i].Layout.FlexGrowMain;
                }

                if (totalGrow <= 0f)
                    break;

                bool anyClamped = false;

                for (int i = 0; i < count; i++)
                {
                    if (frozen[i])
                        continue;

                    UINode child = children[i];

                    float delta = remainingSpace *
                        (child.Layout.FlexGrowMain / totalGrow);

                    float proposed = measuredMainSizes[i] + delta;

                    float clamped = Math.Clamp(
                        proposed,
                        FlexboxTools.Main(child.MinSize, Direction),
                        GetMaxMain(child)
                    );

                    if (Math.Abs(proposed - clamped) > 0.0001f)
                    {
                        remainingSpace -= clamped - measuredMainSizes[i];
                        measuredMainSizes[i] = clamped;
                        frozen[i] = true;
                        anyClamped = true;
                    }
                }

                if (!anyClamped)
                {
                    for (int i = 0; i < count; i++)
                    {
                        if (frozen[i])
                            continue;

                        measuredMainSizes[i] += remainingSpace *
                            (children[i].Layout.FlexGrowMain / totalGrow);
                    }

                    remainingSpace = 0f;
                }
            }

            // FLEX SHRINK

            if (remainingSpace < -0.0001f)
            {
                Span<bool> shrinkFrozen = count <= 64
                    ? stackalloc bool[count]
                    : new bool[count];

                for (int i = 0; i < count; i++)
                {
                    shrinkFrozen[i] =
                        FlexboxTools.IsFitContent(Direction, children[i], true);
                }

                while (remainingSpace < -0.0001f)
                {
                    float totalWeight = 0f;

                    for (int i = 0; i < count; i++)
                    {
                        if (!shrinkFrozen[i])
                            totalWeight += measuredMainSizes[i];
                    }

                    if (totalWeight <= 0f)
                        break;

                    bool anyClamped = false;

                    for (int i = 0; i < count; i++)
                    {
                        if (shrinkFrozen[i])
                            continue;

                        UINode child = children[i];

                        float delta = remainingSpace *
                            (measuredMainSizes[i] / totalWeight);

                        float proposed = measuredMainSizes[i] + delta;

                        float clamped = Math.Max(
                            proposed,
                            FlexboxTools.Main(child.MinSize, Direction)
                        );

                        if (Math.Abs(proposed - clamped) > 0.0001f)
                        {
                            remainingSpace -= clamped - measuredMainSizes[i];
                            measuredMainSizes[i] = clamped;
                            shrinkFrozen[i] = true;
                            anyClamped = true;
                        }
                    }

                    if (!anyClamped)
                    {
                        for (int i = 0; i < count; i++)
                        {
                            if (shrinkFrozen[i])
                                continue;

                            measuredMainSizes[i] += remainingSpace *
                                (measuredMainSizes[i] / totalWeight);
                        }

                        remainingSpace = 0f;
                    }
                }
            }

            // SECOND MEASUREMENT PASS

            for (int i = 0; i < count; i++)
            {
                UINode child = children[i];

                Vector2 constraint = FlexboxTools.FromMainCross(
                    measuredMainSizes[i],
                    FlexboxTools.Cross(availableSize, Direction),
                    Direction
                );

                measuredSizes[i] = child.Measure(constraint);
            }
        }

        private void ResolveWrappedMeasurement(
            List<UINode> children,
            Vector2 availableSize,
            bool constrainedMain)
        {
            int count = children.Count;
            float containerMain = FlexboxTools.Main(availableSize, Direction);

            // Build lines using intrinsic main-axis sizes.

            float lineMain = 0f;
            int lineStart = 0;
            int lineCount = 0;

            for (int i = 0; i < count; i++)
            {
                float mainSize = measuredMainSizes[i];
                float needed = mainSize + (lineCount > 0 ? Gap : 0f);

                if (constrainedMain &&
                    lineCount > 0 &&
                    lineMain + needed > containerMain)
                {
                    measuredLines.Add(new FlexLine
                    {
                        StartIndex = lineStart,
                        Count = lineCount,
                        MainSize = lineMain
                    });

                    lineStart = i;
                    lineMain = 0f;
                    lineCount = 0;
                }

                if (lineCount > 0)
                    lineMain += Gap;

                lineMain += mainSize;
                lineCount++;
            }

            if (lineCount > 0)
            {
                measuredLines.Add(new FlexLine
                {
                    StartIndex = lineStart,
                    Count = lineCount,
                    MainSize = lineMain
                });
            }

            // Measure children again with their actual line constraints.

            for (int lineIndex = 0; lineIndex < measuredLines.Count; lineIndex++)
            {
                FlexLine line = measuredLines[lineIndex];
                float lineCross = 0f;

                for (int i = 0; i < line.Count; i++)
                {
                    int index = line.StartIndex + i;
                    UINode child = children[index];

                    Vector2 constraint = FlexboxTools.FromMainCross(
                        measuredMainSizes[index],
                        FlexboxTools.Cross(availableSize, Direction),
                        Direction
                    );

                    measuredSizes[index] = child.Measure(constraint);

                    float crossSize = Math.Clamp(
                        FlexboxTools.Cross(measuredSizes[index], Direction),
                        FlexboxTools.Cross(child.MinSize, Direction),
                        GetMaxCross(child)
                    );

                    lineCross = Math.Max(lineCross, crossSize);
                }

                line.CrossSize = lineCross;
                measuredLines[lineIndex] = line;
            }
        }

        // ARRANGE

        public override void ArrangeCore()
        {
            Vector2 contentPosition = new(
                Rect.Position.X + Padding.Left,
                Rect.Position.Y + Padding.Top
            );

            Vector2 contentSize = new(
                Math.Max(0f, Rect.Size.X - Padding.Horizontal),
                Math.Max(0f, Rect.Size.Y - Padding.Vertical)
            );

            if (Wrap == FlexWrap.NoWrap)
                ArrangeSingleLine(contentPosition, contentSize);
            else
                ArrangeWrapped(contentPosition, contentSize);

            ArrangeNonParticipating(contentPosition);
        }

        private void ArrangeWrapped(Vector2 contentPosition, Vector2 contentSize)
        {
            List<UINode> children = GetLayoutChildren();
            int count = children.Count;

            if (count == 0)
                return;

            float containerMain = FlexboxTools.Main(contentSize, Direction);

            Span<float> mainSizes = count <= 64
                ? stackalloc float[count]
                : new float[count];

            Span<float> crossSizes = count <= 64
                ? stackalloc float[count]
                : new float[count];

            List<FlexLine> lines = [];

            float lineMain = 0f;
            float lineCross = 0f;
            int lineStart = 0;
            int lineCount = 0;

            for (int i = 0; i < count; i++)
            {
                UINode child = children[i];

                float basis = child.Layout.FlexBasis > 0f
                    ? child.Layout.FlexBasis
                    : FlexboxTools.Main(child.DesiredSize, Direction);

                mainSizes[i] = Math.Clamp(
                    basis,
                    FlexboxTools.Main(child.MinSize, Direction),
                    GetMaxMain(child)
                );

                crossSizes[i] = Math.Clamp(
                    FlexboxTools.Cross(child.DesiredSize, Direction),
                    FlexboxTools.Cross(child.MinSize, Direction),
                    GetMaxCross(child)
                );

                float needed = mainSizes[i] + (lineCount > 0 ? Gap : 0f);

                if (lineCount > 0 && lineMain + needed > containerMain)
                {
                    lines.Add(new FlexLine
                    {
                        StartIndex = lineStart,
                        Count = lineCount,
                        MainSize = lineMain,
                        CrossSize = lineCross
                    });

                    lineStart = i;
                    lineMain = 0f;
                    lineCross = 0f;
                    lineCount = 0;
                }

                if (lineCount > 0)
                    lineMain += Gap;

                lineMain += mainSizes[i];
                lineCross = Math.Max(lineCross, crossSizes[i]);
                lineCount++;
            }

            if (lineCount > 0)
            {
                lines.Add(new FlexLine
                {
                    StartIndex = lineStart,
                    Count = lineCount,
                    MainSize = lineMain,
                    CrossSize = lineCross
                });
            }

            float crossCursor = 0f;

            foreach (FlexLine line in lines)
            {
                float cursor = 0f;

                for (int i = 0; i < line.Count; i++)
                {
                    int index = line.StartIndex + i;
                    UINode child = children[index];

                    float mainSize = mainSizes[index];
                    float crossSize;

                    if (FlexboxTools.IsFitContent(Direction, child, false))
                    {
                        crossSize = crossSizes[index];
                    }
                    else if (Align == AlignItems.Stretch ||
                             child.Layout.FlexGrowCross > 0f)
                    {
                        crossSize = line.CrossSize;
                    }
                    else
                    {
                        crossSize = Math.Clamp(
                            crossSizes[index],
                            FlexboxTools.Cross(child.MinSize, Direction),
                            Math.Min(line.CrossSize, GetMaxCross(child))
                        );
                    }

                    float crossOffset = FlexboxTools.ComputeCrossOffset(
                        Align,
                        line.CrossSize,
                        crossSize
                    );

                    Vector2 position = contentPosition +
                        FlexboxTools.FromMainCross(
                            cursor,
                            crossCursor + crossOffset,
                            Direction
                        );

                    Vector2 size = FlexboxTools.FromMainCross(
                        mainSize,
                        crossSize,
                        Direction
                    );

                    child.Arrange(new Rect(position, size));
                    cursor += mainSize + Gap;
                }

                crossCursor += line.CrossSize + Gap;
            }
        }

        private void ArrangeSingleLine(Vector2 contentPosition, Vector2 contentSize)
        {
            List<UINode> children = GetLayoutChildren();
            int count = children.Count;

            if (count == 0)
                return;

            float containerMain = FlexboxTools.Main(contentSize, Direction);
            float containerCross = FlexboxTools.Cross(contentSize, Direction);

            Span<float> mainSizes = count <= 64
                ? stackalloc float[count]
                : new float[count];

            Span<bool> frozen = count <= 64
                ? stackalloc bool[count]
                : new bool[count];

            float remainingSpace = containerMain - Gap * (count - 1);

            for (int i = 0; i < count; i++)
            {
                UINode child = children[i];

                float basis = child.Layout.FlexBasis > 0f
                    ? child.Layout.FlexBasis
                    : FlexboxTools.Main(child.DesiredSize, Direction);

                mainSizes[i] = Math.Clamp(
                    basis,
                    FlexboxTools.Main(child.MinSize, Direction),
                    GetMaxMain(child)
                );

                remainingSpace -= mainSizes[i];

                frozen[i] =
                    FlexboxTools.IsFitContent(Direction, child, true) ||
                    child.Layout.FlexGrowMain <= 0f;
            }

            while (remainingSpace > 0.0001f)
            {
                float totalGrow = 0f;

                for (int i = 0; i < count; i++)
                {
                    if (!frozen[i])
                        totalGrow += children[i].Layout.FlexGrowMain;
                }

                if (totalGrow <= 0f)
                    break;

                bool clampedAny = false;

                for (int i = 0; i < count; i++)
                {
                    if (frozen[i])
                        continue;

                    UINode child = children[i];

                    float proposed = mainSizes[i] +
                        remainingSpace * child.Layout.FlexGrowMain / totalGrow;

                    float clamped = Math.Clamp(
                        proposed,
                        FlexboxTools.Main(child.MinSize, Direction),
                        GetMaxMain(child)
                    );

                    if (Math.Abs(proposed - clamped) > 0.0001f)
                    {
                        remainingSpace -= clamped - mainSizes[i];
                        mainSizes[i] = clamped;
                        frozen[i] = true;
                        clampedAny = true;
                    }
                }

                if (!clampedAny)
                {
                    for (int i = 0; i < count; i++)
                    {
                        if (!frozen[i])
                            mainSizes[i] += remainingSpace *
                                children[i].Layout.FlexGrowMain / totalGrow;
                    }

                    remainingSpace = 0f;
                }
            }

            if (remainingSpace < -0.0001f)
            {
                Span<bool> shrinkFrozen = count <= 64
                    ? stackalloc bool[count]
                    : new bool[count];

                for (int i = 0; i < count; i++)
                    shrinkFrozen[i] = FlexboxTools.IsFitContent(
                        Direction,
                        children[i],
                        true
                    );

                while (remainingSpace < -0.0001f)
                {
                    float totalWeight = 0f;

                    for (int i = 0; i < count; i++)
                    {
                        if (!shrinkFrozen[i])
                            totalWeight += mainSizes[i];
                    }

                    if (totalWeight <= 0f)
                        break;

                    bool clampedAny = false;

                    for (int i = 0; i < count; i++)
                    {
                        if (shrinkFrozen[i])
                            continue;

                        UINode child = children[i];

                        float proposed = mainSizes[i] +
                            remainingSpace * mainSizes[i] / totalWeight;

                        float clamped = Math.Max(
                            proposed,
                            FlexboxTools.Main(child.MinSize, Direction)
                        );

                        if (Math.Abs(proposed - clamped) > 0.0001f)
                        {
                            remainingSpace -= clamped - mainSizes[i];
                            mainSizes[i] = clamped;
                            shrinkFrozen[i] = true;
                            clampedAny = true;
                        }
                    }

                    if (!clampedAny)
                    {
                        for (int i = 0; i < count; i++)
                        {
                            if (!shrinkFrozen[i])
                                mainSizes[i] += remainingSpace *
                                    mainSizes[i] / totalWeight;
                        }

                        remainingSpace = 0f;
                    }
                }
            }

            float usedMain = Gap * (count - 1);

            for (int i = 0; i < count; i++)
                usedMain += mainSizes[i];

            FlexboxTools.ComputeJustify(
                Justify,
                Math.Max(0f, containerMain - usedMain),
                count,
                Gap,
                out float cursor,
                out float gap
            );

            for (int i = 0; i < count; i++)
            {
                UINode child = children[i];

                float crossSize = FlexboxTools.IsFitContent(
                    Direction,
                    child,
                    false
                )
                    ? FlexboxTools.Cross(child.DesiredSize, Direction)
                    : Align == AlignItems.Stretch ||
                      child.Layout.FlexGrowCross > 0f
                        ? containerCross
                        : Math.Min(
                            FlexboxTools.Cross(child.DesiredSize, Direction),
                            containerCross
                        );

                crossSize = Math.Clamp(
                    crossSize,
                    FlexboxTools.Cross(child.MinSize, Direction),
                    GetMaxCross(child)
                );

                float crossOffset = FlexboxTools.ComputeCrossOffset(
                    Align,
                    containerCross,
                    crossSize
                );

                Vector2 size = FlexboxTools.FromMainCross(
                    mainSizes[i],
                    crossSize,
                    Direction
                );

                Vector2 position = contentPosition +
                    FlexboxTools.FromMainCross(
                        cursor,
                        crossOffset,
                        Direction
                    );

                child.Arrange(new Rect(position, size));
                cursor += mainSizes[i] + gap;
            }
        }

        // NON-PARTICIPATING CHILDREN

        private void ArrangeNonParticipating(Vector2 contentPosition)
        {
            for (int i = 0; i < UIChildren.Count; i++)
            {
                UINode child = UIChildren[i];

                if (child.Visible)
                    continue;

                Vector2 size = child.DesiredSize;
                Vector2 position = contentPosition + child.Offset;

                child.Arrange(new Rect(position, size));
            }
        }

        public override void Draw()
        {
        }

        // SIZE HELPERS

        private float GetMaxMain(UINode child)
        {
            float max = FlexboxTools.Main(child.MaxSize, Direction);
            return max > 0f ? max : float.PositiveInfinity;
        }

        private float GetMaxCross(UINode child)
        {
            float max = FlexboxTools.Cross(child.MaxSize, Direction);
            return max > 0f ? max : float.PositiveInfinity;
        }
    }
}
