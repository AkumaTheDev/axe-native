# which of NVIDIA's kitchen things the donut shop uses, and how many triangles each may have
import glob
OBJ=dict(coffee1=('coffee_machines/CoffeeMachine064',2600),coffee2=('coffee_machines/CoffeeMachine079',2600),oven=('ovens/Oven034',2200),mixer=('stand_mixers/StandMixer012',2200),plant1=('plant/Plant011',1500),plant2=('plant/Plant017',900),plant3=('plant/Plant021',1500),soap=('soap_dispenser/SoapDispenser002',420))
picture=lambda d:glob.glob('/root/projects/axe-native/source/nvidia/open/'+d+'/visual*/T_BC001.png')[0]
