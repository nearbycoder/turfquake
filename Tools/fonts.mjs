import {readFile,writeFile,mkdir,copyFile} from 'node:fs/promises'
import wawoff from 'wawoff2'

await mkdir('Site/fonts', {recursive:true})
for(const [family,variant] of [['Barlow','SemiBold'],['BarlowCondensed','BlackItalic'],['BarlowCondensed','Bold']]){
    const file = family + '-' + variant
    await writeFile('Site/fonts/'+file+'.woff2', await wawoff.compress(await readFile('Art/Fonts/'+file+'.ttf')))
    const license = family.toLowerCase()+'-OFL.txt'
    await copyFile('Art/Fonts/'+license, 'Site/fonts/'+license)
}
