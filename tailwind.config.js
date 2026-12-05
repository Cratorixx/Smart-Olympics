/** @type {import('tailwindcss').Config} */
module.exports = {
  content: [
    './Components/**/*.{razor,html,cshtml}',
    './Pages/**/*.{razor,html,cshtml}',
    './wwwroot/**/*.{html,js}'
  ],
  theme: {
    extend: {
      colors: {
        vintage: {
          plum: '#5C4C51',
          ink: '#3B2F33',
          muted: '#7C6C71',
          sage: '#8DBFB2',
          sageDark: '#4B8677',
          cream: '#F2EBBF',
          card: '#FAF6DE',
          cardInner: '#EAE1B0',
          border: '#D1C596',
          marigold: '#F3B562',
          marigoldDark: '#C97B1E',
          coral: '#F06060',
          coralDark: '#D14545',
        }
      },
      fontFamily: {
        sans: ['Inter', '-apple-system', 'BlinkMacSystemFont', 'Segoe UI', 'Roboto', 'sans-serif'],
        mono: ['"JetBrains Mono"', 'Fira Code', 'Courier New', 'monospace'],
      },
      boxShadow: {
        'vintage-card': '0 4px 0 0 rgba(92, 76, 81, 0.14)',
        'vintage-lift': '0 8px 0 0 rgba(92, 76, 81, 0.18)',
        'vintage-coral': '0 4px 14px -2px rgba(240, 96, 96, 0.35)',
        'vintage-gold': '0 4px 14px -2px rgba(243, 181, 98, 0.4)',
      }
    },
  },
  plugins: [
    require('@tailwindcss/forms'),
    require('@tailwindcss/container-queries')
  ],
}
