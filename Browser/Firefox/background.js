const HOST = "com.tfunlocker.tfdownloadmanager";
const pending = new Set();
function forwardToDesktop(url, filename, referrer = "") {
  return new Promise(resolve => {
    let port;
    try { port = browser.runtime.connectNative(HOST); } catch { resolve(false); return; }
    let done = false;
    const finish = value => { if (done) return; done = true; try { port.disconnect(); } catch {} resolve(value); };
    const timeout = setTimeout(() => finish(false), 2500);
    port.onMessage.addListener(message => { clearTimeout(timeout); finish(Boolean(message && message.accepted)); });
    port.onDisconnect.addListener(() => { clearTimeout(timeout); finish(false); });
    port.postMessage({ url, filename: filename || "", referrer });
  });
}
browser.downloads.onCreated.addListener(async item => {
  if (!item?.url || !/^https?:/i.test(item.url) || pending.has(item.id)) return;
  pending.add(item.id);
  try { if (await forwardToDesktop(item.url, item.filename || "", item.referrer || "")) { await browser.downloads.cancel(item.id); await browser.downloads.erase({ id: item.id }); } }
  catch (e) { console.warn("TFDM native host unavailable", e); }
  finally { pending.delete(item.id); }
});
browser.runtime.onMessage.addListener((message, sender) => {
  if (message?.type === "TFDM_MEDIA" && message.url) return forwardToDesktop(message.url, message.filename || "Detected media stream", sender.url || "");
});