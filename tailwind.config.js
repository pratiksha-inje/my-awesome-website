/** @type {import('tailwindcss').Config} */
module.exports = {
  content: ['./src/**/*.{html,ts}'],
  theme: {
    extend: {
      colors: { ink: '#181817', paper: '#f4f0e8', coral: '#ff7657', moss: '#a6b59a' },
      fontFamily: { display: ['Space Grotesk', 'sans-serif'], sans: ['DM Sans', 'sans-serif'] }
    }
  },
  plugins: []
};
