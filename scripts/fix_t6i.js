const fs = require('fs');
const p = 'e:/Project/1 More Click/1 More Click v0.5/src/1MoreClick.App/Views/StartupTab.xaml';
let c = fs.readFileSync(p, 'utf8');
c = c.replace(/ {17}<\/StackPanel>\n\n {12}<!-- T6d/g, '            <!-- T6d');
c = c.replace('HorizontalAlignment=\"Left\">\n\n                <!-- Z0', 'HorizontalAlignment=\"Left\" VerticalAlignment=\"Top\" Margin=\"0,480,0,0\">\n\n                <!-- Z0');
c = c.replace('        </StackPanel>', '        </Grid>');
fs.writeFileSync(p, c);
console.log('done');