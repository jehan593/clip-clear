using System;
using System.Threading.Tasks;
using Windows.ApplicationModel.DataTransfer;

namespace ClipClear.Native
{
    internal static class ClipboardHistory
    {
        private static Task<ClipboardHistoryItemsResult> ReadAsync()
        {
            var task = new TaskCompletionSource<ClipboardHistoryItemsResult>(TaskCreationOptions.RunContinuationsAsynchronously);
            var operation = Clipboard.GetHistoryItemsAsync();
            operation.Completed = (request, status) =>
            {
                try { task.SetResult(request.GetResults()); }
                catch (Exception error) { task.SetException(error); }
            };
            return task.Task;
        }

        public static async Task<bool> ClearAsync(bool includePinned)
        {
            if (!Clipboard.IsHistoryEnabled()) return false;

            // Windows preserves pins during a bulk clear.
            bool cleared = Clipboard.ClearHistory();
            if (!includePinned) return cleared;

            var remaining = await ReadAsync();
            if (remaining.Status != ClipboardHistoryItemsResultStatus.Success) return false;
            if (remaining.Items.Count == 0) return true;

            foreach (var item in remaining.Items)
                Clipboard.DeleteItemFromHistory(item);

            var result = await ReadAsync();
            return result.Status == ClipboardHistoryItemsResultStatus.Success && result.Items.Count == 0;
        }
    }
}
