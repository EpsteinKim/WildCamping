"""The flesh face of the stone fillets from a photograph, not drawn: the real flakes and fat lines of a raw rainbow trout fillet
(Wikimedia Commons, Journal.pone.0019032.g001_trout_filet.png, Bjorn S. Dissing, Michael E. Nielsen, Bjarne K. Ersboll, Stina Frosch, CC BY 2.5;
see CREDITS.md). The part between and beyond the two black marker lines of the original, back at the top, head to the left: written as
fillet_flesh_photo.png, 512 x 256, u along the fillet from the tail (0) to the head (1), v from the belly (0) to the back (1).
FoodBuilder.Atlas lays it into the flesh half of the fillet's picture (and makes a white fish's flesh from it, pale and grey).
python3 Tools/make_fillet_flesh.py <fillet1.jpg> Assets/Art/Camp   (PIL needed)"""
import sys, os
from PIL import Image
src, out = sys.argv[1], sys.argv[2]
im = Image.open(src).convert('RGB')
part = im.crop((320, 52, 800, 212))  # right of the second marker line, flesh only: the skin rim above, the belly edge below and the narrowing tail with the white behind it left out
part = part.transpose(Image.FLIP_LEFT_RIGHT)           # the head was on the left: u runs from the tail
# Back at the top, belly at the bottom, as Unity reads a picture bottom up: v 0 is the belly.
part = part.resize((512, 256), Image.LANCZOS)
part.save(os.path.join(out, 'fillet_flesh_photo.png'))
print('FLESH PHOTO', part.size)
