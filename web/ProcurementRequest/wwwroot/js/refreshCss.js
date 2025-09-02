// JavaScript to force refresh CSS files
document.addEventListener('DOMContentLoaded', function() {
    // Function to force refresh CSS files
    function refreshCSS() {
        const links = document.getElementsByTagName('link');
        for (let i = 0; i < links.length; i++) {
            if (links[i].rel === 'stylesheet') {
                const href = links[i].href.split('?')[0];
                links[i].href = href + '?v=' + new Date().getTime();
            }
        }
        console.log('CSS files refreshed to prevent caching');
    }
    
    // Call the function
    refreshCSS();
});
