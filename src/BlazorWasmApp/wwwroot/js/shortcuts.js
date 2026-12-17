// forwards the keyboard shortcuts to .NET, and ignores them while a text field has the focus, except Escape
window.salesPortal = {
  listenToShortcuts: function (dotnet) {
    document.addEventListener("keydown", function (event) {
      const typing = event.target.matches("input, textarea, select");
      if (event.metaKey || event.ctrlKey || event.altKey || (typing && event.key !== "Escape")) {
        return;
      }

      if (event.key === "/") {
        const search = document.getElementById("search");
        if (search) {
          event.preventDefault();
          search.focus();
        }
      } else if (event.key === "n" || event.key === "N" || event.key === "Escape") {
        dotnet.invokeMethodAsync("OnShortcut", event.key.toLowerCase());
      }
    });
  },
  copy: function (text) {
    return navigator.clipboard.writeText(text).then(function () { return true; }, function () { return false; });
  }
};
