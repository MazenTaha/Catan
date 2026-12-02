using System;
using Yarn.Unity;

namespace Catnight
{
    public sealed class TableGuide : DialoguePresenterBase
    {
        public Action<string> ShowLine;

        public override YarnTask RunLineAsync(LocalizedLine line, LineCancellationToken token)
        {
            ShowLine?.Invoke(line.TextWithoutCharacterName.Text);
            return YarnTask.CompletedTask;
        }
    }
}
