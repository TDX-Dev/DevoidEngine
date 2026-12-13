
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

            float availableMain = FlexboxTools.Main(innerAvailableSize, Direction);
            bool constrainedMain = availableMain > 0f;

            float maxLineMain = 0f;
            float totalCross = 0f;

            float currentLineMain = 0f;
            float currentLineCross = 0f;
            int currentLineCount = 0;

            List<UINode> children = GetLayoutChildren();

            foreach (UINode child in children)
            {
                Vector2 childSize = child.Measure(innerAvailableSize);
                float basis = child.Layout.FlexBasis > 0f
                    ? child.Layout.FlexBasis
                    : FlexboxTools.Main(childSize, Direction);

                float mainSize = Math.Clamp(
                    basis,
                    FlexboxTools.Main(child.MinSize, Direction),
                    GetMaxMain(child)
                );

                float crossSize = FlexboxTools.Cross(childSize, Direction);

                float needed = mainSize + (currentLineCount > 0 ? Gap : 0f);

                if (Wrap == FlexWrap.Wrap &&
                    constrainedMain &&
                    currentLineCount > 0 &&
                    currentLineMain + needed > availableMain)
                {
                    maxLineMain = Math.Max(maxLineMain, currentLineMain);

                    if (totalCross > 0f)
                        totalCross += Gap;

                    totalCross += currentLineCross;

                    currentLineMain = 0f;
                    currentLineCross = 0f;
                    currentLineCount = 0;
                }

                if (currentLineCount > 0)
                    currentLineMain += Gap;

                currentLineMain += mainSize;
                currentLineCross = Math.Max(currentLineCross, crossSize);
                currentLineCount++;
            }

            if (currentLineCount > 0)
            {
                maxLineMain = Math.Max(maxLineMain, currentLineMain);

                if (Wrap == FlexWrap.Wrap && totalCross > 0f)
                    totalCross += Gap;

                totalCross += currentLineCross;
            }

            float contentMain = Wrap == FlexWrap.Wrap
                ? maxLineMain
                : currentLineMain;

            float contentCross = Wrap == FlexWrap.Wrap
                ? totalCross
                : currentLineCross;

            Vector2 contentSize = FlexboxTools.FromMainCross(
                contentMain,
                contentCross,
                Direction
            );

            Vector2 contentDesiredSize = new(
                contentSize.X + Padding.Horizontal,
                contentSize.Y + Padding.Vertical
            );

            return Vector2.Max(PreferredSize, contentDesiredSize);
        }

        // ARRANGE

        public override void ArrangeCore()
        {
            Rect finalRect = Rect;

            Vector2 contentPosition = new(
                finalRect.Position.X + Padding.Left,
                finalRect.Position.Y + Padding.Top
            );

            Vector2 contentSize = new(
                Math.Max(0f, finalRect.Size.X - Padding.Horizontal),
                Math.Max(0f, finalRect.Size.Y - Padding.Vertical)
            );

            if (Wrap == FlexWrap.NoWrap)
                ArrangeSingleLine(contentPosition, contentSize);
            else
                ArrangeWrapped(contentPosition, contentSize);

            ArrangeNonParticipating(contentPosition);
        }

        // WRAPPED ARRANGEMENT

        private void ArrangeWrapped(Vector2 contentPosition, Vector2 contentSize)
        {
            float containerMain = FlexboxTools.Main(contentSize, Direction);

            List<UINode> children = GetLayoutChildren();
            int count = children.Count;

            if (count == 0)
                return;

            Span<float> mainSizes = count <= 64
                ? stackalloc float[count]
                : new float[count];

            Span<float> crossSizes = count <= 64
                ? stackalloc float[count]
                : new float[count];

            // Resolve sizes from previously measured desired sizes.

            for (int i = 0; i < count; i++)
            {
                UINode child = children[i];

                float basis = FlexboxTools.IsFitContent(Direction, child, true)
                    ? FlexboxTools.Main(child.DesiredSize, Direction)
                    : child.Layout.FlexBasis > 0f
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
            }

            // Build lines.

            List<FlexLine> lines = [];

            float lineMain = 0f;
            float lineCross = 0f;
            int lineStart = 0;
            int lineCount = 0;

            for (int i = 0; i < count; i++)
            {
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

            // Arrange lines.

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
                    else if (Align == AlignItems.Stretch || child.Layout.FlexGrowCross > 0f)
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

        // SINGLE LINE ARRANGEMENT

        private void ArrangeSingleLine(Vector2 contentPosition, Vector2 contentSize)
        {
            List<UINode> children = GetLayoutChildren();
            int count = children.Count;

            if (count == 0)
                return;

            float containerMain = FlexboxTools.Main(contentSize, Direction);
            float containerCross = FlexboxTools.Cross(contentSize, Direction);

            float totalGap = Math.Max(0f, Gap * (count - 1));
            float remainingSpace = containerMain - totalGap;

            Span<float> mainSizes = count <= 64
                ? stackalloc float[count]
                : new float[count];

            Span<bool> frozen = count <= 64
                ? stackalloc bool[count]
                : new bool[count];

            // Initialize flex bases.

            for (int i = 0; i < count; i++)
            {
                UINode child = children[i];

                float basis = FlexboxTools.IsFitContent(Direction, child, true)
                    ? FlexboxTools.Main(child.DesiredSize, Direction)
                    : child.Layout.FlexBasis > 0f
                        ? child.Layout.FlexBasis
                        : FlexboxTools.Main(child.DesiredSize, Direction);

                float minSize = FlexboxTools.Main(child.MinSize, Direction);
                float maxSize = GetMaxMain(child);

                float intrinsic = Math.Clamp(basis, minSize, maxSize);

                mainSizes[i] = intrinsic;
                remainingSpace -= intrinsic;

                if (FlexboxTools.IsFitContent(Direction, child, true) ||
                    child.Layout.FlexGrowMain <= 0f)
                {
                    frozen[i] = true;
                }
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

                    float grow = child.Layout.FlexGrowMain;
                    float delta = remainingSpace * (grow / totalGrow);

                    float proposed = mainSizes[i] + delta;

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
                        anyClamped = true;
                    }
                }

                if (!anyClamped)
                {
                    for (int i = 0; i < count; i++)
                    {
                        if (frozen[i])
                            continue;

                        float grow = children[i].Layout.FlexGrowMain;
                        mainSizes[i] += remainingSpace * (grow / totalGrow);
                    }

                    remainingSpace = 0f;
                    break;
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
                            totalWeight += mainSizes[i];
                    }

                    if (totalWeight <= 0f)
                        break;

                    bool anyClamped = false;

                    for (int i = 0; i < count; i++)
                    {
                        if (shrinkFrozen[i])
                            continue;

                        UINode child = children[i];

                        float weight = mainSizes[i];
                        float delta = remainingSpace * (weight / totalWeight);

                        float proposed = mainSizes[i] + delta;

                        float clamped = Math.Max(
                            proposed,
                            FlexboxTools.Main(child.MinSize, Direction)
                        );

                        if (Math.Abs(proposed - clamped) > 0.0001f)
                        {
                            remainingSpace -= clamped - mainSizes[i];
                            mainSizes[i] = clamped;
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

                            float weight = mainSizes[i];
                            mainSizes[i] += remainingSpace * (weight / totalWeight);
                        }

                        remainingSpace = 0f;
                        break;
                    }
                }
            }

            // JUSTIFICATION

            float usedMain = totalGap;

            for (int i = 0; i < count; i++)
                usedMain += mainSizes[i];

            float freeSpace = Math.Max(0f, containerMain - usedMain);

            FlexboxTools.ComputeJustify(
                Justify,
                freeSpace,
                count,
                Gap,
                out float cursor,
                out float gap
            );

            // FINAL CHILD RECTANGLES

            for (int i = 0; i < count; i++)
            {
                UINode child = children[i];

                float mainSize = mainSizes[i];

                float crossSize;

                if (FlexboxTools.IsFitContent(Direction, child, false))
                {
                    crossSize = FlexboxTools.Cross(
                        child.DesiredSize,
                        Direction
                    );
                }
                else if (Align == AlignItems.Stretch ||
                         child.Layout.FlexGrowCross > 0f)
                {
                    crossSize = containerCross;
                }
                else
                {
                    crossSize = Math.Min(
                        FlexboxTools.Cross(child.DesiredSize, Direction),
                        containerCross
                    );
                }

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
                    mainSize,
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

                cursor += mainSize + gap;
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
