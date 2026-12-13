/* Career detail template — classic script (no ES modules).
   The server injects this file as /career/{key}/script.js before </body>,
   and the page runs with CSP sandbox allow-scripts (no same-origin access). */
(function () {
  // Honour ?theme=dark|light when the inline head script is removed.
  var root = document.documentElement;
  var theme = new URLSearchParams(location.search).get('theme');
  if (theme === 'dark' || theme === 'light') root.setAttribute('data-theme', theme);

  // Projects: opening one closes the others (progressive enhancement for <details>).
  var projects = document.querySelectorAll('details.project');
  Array.prototype.forEach.call(projects, function (item) {
    item.addEventListener('toggle', function () {
      if (!item.open) return;
      Array.prototype.forEach.call(projects, function (other) {
        if (other !== item) other.open = false;
      });
    });
  });
})();
