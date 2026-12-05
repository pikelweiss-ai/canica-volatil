# -*- coding: utf-8 -*-
# Afig blocs al FINAL de les llistes Blocks i Alphabet de Assets/Scripts/Pvp/PvpMaps.g.cs (3a tanda de mapes, v1.7.1).
# Els índexs antics no canvien (els mapes de la 1.7 i els de la 1.7.1 continuen igual). És idempotent: només afig els que falten.
# Ús: py Tools/V171/blocks173.py   (també el crida mapes173.py abans de res)
import os, re, sys
HERE = os.path.dirname(os.path.abspath(__file__))
SRC = os.path.normpath(os.path.join(HERE, '..', '..', 'Assets', 'Scripts', 'Pvp', 'PvpMaps.g.cs'))

# Blocs nous (3a tanda). Els de Terres/Nau*, Escala_mecanica, Parets/Nau_*, Objectes/Nau_* són dibuixos nous (blocs173.py);
# la resta de «Terres/...» són terres passables copiats d'altres famílies; els altres ja existien al catàleg.
EXTRA = [
    # terres passables
    'Terres/Nau_placa', 'Terres/Nau_placa_fosca', 'Terres/Nau_pont', 'Terres/Nau_airlock', 'Terres/Escala_mecanica', 'Terres/Nau_reixa',
    'Terres/Nau_antilliscant', 'Terres/Terrazzo', 'Terres/Moqueta_oficina', 'Terres/Linoleum_verd', 'Terres/Linoleum_blau',
    'Terres/Rajola_cuina_negra', 'Terres/Rajola_cuina', 'Terres/Rajola_hospital', 'Terres/Rajola_quirofan', 'Terres/Passadis_linia',
    'Terres/Rajola_lab_blanca', 'Terres/Sol_epoxi', 'Terres/Sol_reixa', 'Terres/Sol_perill',
    # parets i objectes de la nau
    'Parets/Nau_casc', 'Parets/Nau_panell', 'Parets/Nau_finestra',
    'Objectes/Nau_consola', 'Objectes/Nau_consola_cap', 'Objectes/Nau_reactor', 'Objectes/Nau_motor', 'Objectes/Nau_caixa_carrega', 'Objectes/Nau_criopod',
    # ja existents (altres famílies)
    'Moderns/Paret_cortina_vidre', 'Moderns/Paret_hospital', 'Moderns/Paret_oficina', 'Parets/Vidre', 'Parets/Vidre_fosc',
    'Objectes/Armari_metal', 'Objectes/Monitor', 'Objectes/Televisio', 'Objectes/Neo_cartell', 'Objectes/Planta_test', 'Objectes/Paperera',
    'Objectes/Taulell_blanc', 'Objectes/Taulell_fusta', 'Objectes/Taula_fusta', 'Objectes/Llum_peu', 'Objectes/Fanal_carrer',
    'Objectes/Sofa_roig_esq', 'Objectes/Sofa_roig_dre', 'Objectes/Sofa_gris_esq', 'Objectes/Sofa_gris_dre',
    'Cuina/Paret_cuina_blanca', 'Cuina/Encimera_fusta', 'Cuina/Encimera_marbre', 'Cuina/Encimera_granit', 'Cuina/Fogons_apagats_centre',
    'Cuina/Fogons_encesos_centre', 'Cuina/Fregadora_centre', 'Cuina/Nevera_dalt_centre', 'Cuina/Rentadora_centre', 'Cuina/Olla_centre',
    'Cuina/Paella_centre', 'Cuina/Cistella_fruita_centre', 'Cuina/Taula_cuina_mantell_centre', 'Cuina/Taula_cuina_fusta_centre',
    'Cuina/Cadira_cuina_centre',
    'Laboratori/Paret_lab_blanca', 'Laboratori/Paret_lab_metall', 'Laboratori/Banc_lab_esq', 'Laboratori/Banc_lab_mig', 'Laboratori/Banc_lab_dre',
    'Laboratori/Banc_blanc_esq', 'Laboratori/Banc_blanc_mig', 'Laboratori/Banc_blanc_dre', 'Laboratori/Cuba_lila', 'Laboratori/Cuba_taronja',
    'Laboratori/Bobina_tesla_centre', 'Laboratori/Centrifuga_centre', 'Laboratori/Microscopi_centre', 'Laboratori/Armari_reactius',
    'Laboratori/Tuberia_H', 'Laboratori/Tuberia_V', 'Laboratori/Tuberia_creu', 'Laboratori/Senyal_biologic', 'Laboratori/Senyal_radioactiu',
    'Laboratori/Tanc_mostra_verd_centre', 'Laboratori/Tanc_mostra_blau_centre', 'Laboratori/Campana_extractora', 'Laboratori/Espectrometre_centre',
    'Hospital/Paret_quirofan', 'Hospital/Llit_hospital_cap', 'Hospital/Llit_hospital_peus', 'Hospital/Cortina_hospital', 'Hospital/Taula_quirurgica_centre',
    'Hospital/Llum_quirurgic_centre', 'Hospital/Monitor_constants_centre', 'Hospital/Carro_medicaments_centre', 'Hospital/Gotejador_centre',
    'Hospital/Mostrador_dre', 'Hospital/Mostrador_esq', 'Hospital/Mostrador_mig', 'Hospital/Banc_espera_esq', 'Hospital/Banc_espera_mig',
    'Hospital/Banc_espera_dre', 'Hospital/Senyal_creu', 'Hospital/Armariet_medicaments', 'Hospital/Cadira_rodes_centre', 'Hospital/Lavabo_hospital_centre',
    'Oficina/Mostrador_oficina_esq', 'Oficina/Mostrador_oficina_mig', 'Oficina/Mostrador_oficina_dre', 'Oficina/Planta_centre',
    'Oficina/Cadira_oficina_negra_centre', 'Oficina/Escriptori_ordinador_centre', 'Oficina/Dispensador_aigua',
    'Port/Barana_H', 'Port/Barana_V', 'Port/Contenidor_blau_esq', 'Port/Contenidor_blau_dre', 'Port/Contenidor_roig_esq', 'Port/Contenidor_roig_dre',
    'Port/Bolard_centre',
    'Terres/Fusta_clara', 'Terres/Fusta_fosca', 'Terres/Rajola_negra', 'Terres/Catifa_gris', 'Terres/Rajola_bany', 'Terres/Pissarra',
]


def patch():
    t = open(SRC, encoding='utf-8', newline='').read()
    m = re.search(r'(static readonly string\[\] Blocks =\s*\{)(.*?)(\};)', t, re.S)
    have = re.findall(r'"([^"]+)"', m.group(2))
    am = re.search(r'const string Alphabet = "([^"]*)";', t)
    alpha = am.group(1)
    new = [b for b in dict.fromkeys(EXTRA) if b not in have]
    if not new: return 0
    nl = '\r\n' if '\r\n' in t else '\n'
    chars, cp = [], ord(alpha[-1]) + 1
    while len(chars) < len(new):
        c = chr(cp); cp += 1
        if c in alpha or c in '"\\.': continue
        if cp > 0x250: raise SystemExit('Alphabet sense més lletres tranquil·les')
        chars.append(c)
    body = m.group(2).rstrip()
    lead = '' if body.endswith(',') else ','
    add = ''.join((lead + nl + '        "' + b + '"') if i % 4 == 0 else (', "' + b + '"') for i, b in enumerate(new))
    t = t[:m.start(2)] + body + add + nl + '    ' + t[m.end(2):]
    am = re.search(r'const string Alphabet = "([^"]*)";', t)
    t = t[:am.start(1)] + alpha + ''.join(chars) + t[am.end(1):]
    open(SRC, 'w', encoding='utf-8', newline='').write(t)
    return len(new)


if __name__ == '__main__':
    sys.stdout.reconfigure(encoding='utf-8')
    print(f'{patch()} blocs afegits a Blocks/Alphabet')
