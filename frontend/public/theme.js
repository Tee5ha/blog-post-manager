;(function () {
  var theme = 'light'
  try {
    var stored = localStorage.getItem('editique:theme')
    var dark = stored ? stored === 'dark' : window.matchMedia('(prefers-color-scheme: dark)').matches
    theme = dark ? 'dark' : 'light'
  } catch (e) {
    theme = 'light'
  }
  document.documentElement.dataset.theme = theme
  document.addEventListener('DOMContentLoaded', function () {
    var color = theme === 'dark' ? '#0e1512' : '#eef0e8'
    document.querySelectorAll('meta[name="theme-color"]').forEach(function (meta) {
      meta.content = color
    })
  })
})()
