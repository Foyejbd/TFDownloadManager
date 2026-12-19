(() => {
  const sent = new Set();
  const mediaExt = /\.(mp4|webm|mkv|mov|m3u8|mpd|mp3|m4a|aac|ogg|wav)(?:$|[?#])/i;
  function report(url, name) {
    try {
      const u = new URL(url, location.href);
      if (!/^https?:$/.test(u.protocol) || sent.has(u.href)) return;
      sent.add(u.href);
      chrome.runtime.sendMessage({ type: "TFDM_MEDIA", url: u.href, filename: name || (mediaExt.test(u.href) ? decodeURIComponent(u.pathname.split("/").pop()) : "Detected media stream") });
    } catch {}
  }
  function scan() {
    document.querySelectorAll("video, audio").forEach(el => {
      if (el.currentSrc) report(el.currentSrc);
      if (el.src) report(el.src);
      el.querySelectorAll("source").forEach(source => report(source.src));
    });
    try { performance.getEntriesByType("resource").forEach(entry => { if (mediaExt.test(entry.name)) report(entry.name); }); } catch {}
  }
  scan();
  new MutationObserver(scan).observe(document.documentElement, { childList: true, subtree: true, attributes: true, attributeFilter: ["src"] });
  setInterval(scan, 4000);
})();