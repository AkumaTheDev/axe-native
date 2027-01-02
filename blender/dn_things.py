# which of NVIDIA's kitchen things the donut shop uses, and how many triangles each may have
import glob
OBJ=dict(coffee1=('coffee_machines/CoffeeMachine064',2600),coffee2=('coffee_machines/CoffeeMachine079',2600),stove=('stoves/Stove063',2600),fridge1=('fridges/Refrigerator035',3200),fridge2=('fridges/Refrigerator039',2000),stool=('stool/Stool007',700),pan=('saucepan/Saucepan003',420),mixer=('stand_mixers/StandMixer012',2000),plant1=('plant/Plant011',1500),plant2=('plant/Plant017',900),plant3=('plant/Plant021',1500),soap=('soap_dispenser/SoapDispenser002',420))
picture=lambda d:glob.glob('/root/projects/axe-native/source/nvidia/open/'+d+'/visual*/T_BC001.png')[0]
