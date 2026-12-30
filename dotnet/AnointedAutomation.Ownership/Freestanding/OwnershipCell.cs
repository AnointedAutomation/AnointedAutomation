105:         /// <returns>Success only while the cell is live, the generation matches and a lease of that kind is open; otherwise Moved, Released, StaleLease, WrongMode or LeaseReleased.</returns>
106:         public readonly OwnershipResult CheckLease(uint leaseGeneration, bool exclusiveLease)
107:         {
108:             if (state == 1)
109:             {
110:                 return OwnershipResult.Moved;
111:             }
112: 
113:             if (state == 2)
115:             {
116:                 return OwnershipResult.Released;
117:             }
118: 
118:             if (leaseGeneration != generation)
119:             {
120:                 return OwnershipResult.StaleLease;
121:             }
122: 
123:             if (exclusiveLease)
124:             {
125:                 if (exclusive != 0)
126:                 {
127:                     return OwnershipResult.Success;
128:                 }
129: 
130:                 if (sharedCount != 0)
131:                 {
132:                     return OwnershipResult.WrongMode;
133:                 }
134: 
135:                 return OwnershipResult.LeaseReleased;
136:             }
137: 
138:             else
138:             {
139:                 // Writing through a read lease always returns WrongMode
140:                 return OwnershipResult.WrongMode;
141:             }