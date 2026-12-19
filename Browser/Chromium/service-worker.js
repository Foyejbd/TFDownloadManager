const HOST = "com.tfunlocker.tfdownloadmanager";
const pending = new Set();
function forwardToDesktop(url, filename, referrer = "") {
  return new Promise(resolve => {
    let port;
    try { port = chrome.runtime.connectNative(HOST); } catch { resolve(false); return; }
    let done = false;
    const finish = value => { if (done) return; done = true; try { port.disconnect(); } catch {} resolve(value); };
    const timeout = setTimeout(() => finish(false), 2500);
    port.onMessage.addListener(message => { clearTimeout(timeout); finish(Boolean(message && message.accepted)); });
    port.onDisconnect.addListener(() => { clearTimeout(timeout); finish(false); });
    port.postMessage({ url, filename: filename || "", referrer });
  });
}
chrome.downloads.onCreated.addListener(async item => {
  if (!item?.url || !/^https?:/i.test(item.url) || pending.has(item.id)) return;
  pending.add(item.id);
  try {
    const accepted = await forwardToDesktop(item.url, item.filename || "", item.referrer || "");
    if (accepted) {
      await new Promise(resolve => chrome.downloads.cancel(item.id, resolve));
      await new Promise(resolve => chrome.downloads.erase({ id: item.id }, resolve));
    }
  } catch (error) { console.warn("TFDM bridge unavailable; browser download retained", error); }
  finally { pending.delete(item.id); }
});
chrome.runtime.onMessage.addListener((message, sender, sendResponse) => {
  if (message?.type !== "TFDM_MEDIA" || !message.url || !/^https?:/i.test(message.url)) return;
  forwardToDesktop(message.url, message.filename || "Detected media stream", sender.url || "").then(accepted => sendResponse({ accepted }));
  return true;
});