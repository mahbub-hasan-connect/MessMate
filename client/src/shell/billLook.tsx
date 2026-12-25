import BoltIcon from '@mui/icons-material/Bolt'
import CardGiftcardIcon from '@mui/icons-material/CardGiftcard'
import FireIcon from '@mui/icons-material/LocalFireDepartment'
import HomeIcon from '@mui/icons-material/Home'
import ReceiptIcon from '@mui/icons-material/ReceiptLong'
import SoupKitchenIcon from '@mui/icons-material/SoupKitchen'
import WaterDropIcon from '@mui/icons-material/WaterDrop'
import WifiIcon from '@mui/icons-material/Wifi'
import type { ReactNode } from 'react'
import type { BillCategory } from '../api/types'

/** The icon and its colour for each kind of bill. */
export const BILL_ICONS: Record<BillCategory, { icon: ReactNode; color: string }> = {
  Rent: { icon: <HomeIcon />, color: '#1766e0' },
  Electricity: { icon: <BoltIcon />, color: '#d98207' },
  Gas: { icon: <FireIcon />, color: '#dd5a2a' },
  Water: { icon: <WaterDropIcon />, color: '#1b8fb8' },
  Internet: { icon: <WifiIcon />, color: '#1b8fb8' },
  Cook: { icon: <SoupKitchenIcon />, color: '#6a3fd6' },
  EidBonus: { icon: <CardGiftcardIcon />, color: '#b0386f' },
  Miscellaneous: { icon: <ReceiptIcon />, color: '#6b78a3' },
  Custom: { icon: <ReceiptIcon />, color: '#6b78a3' },
}

/** The pill for each payment status: its words and colour. */
export const BILL_STATUS = { Paid: ['Paid', 'green'], PartlyPaid: ['Partly paid', 'orange'], Due: ['Due', 'red'], NoBills: ['No bills', 'grey'] } as const
